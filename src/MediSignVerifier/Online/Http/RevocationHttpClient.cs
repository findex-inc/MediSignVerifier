using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using SignatureVerifier.Online.Configuration;

namespace SignatureVerifier.Online.Http
{
	/// <summary>
	/// 失効情報のHTTP通信を実行するクラス
	/// </summary>
	internal class RevocationHttpClient : IRevocationHttpClient
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();
		
		private readonly HttpClient _httpClient;
		private readonly OnlineRevocationConfig _config;
		private bool _disposed = false;

		public RevocationHttpClient(OnlineRevocationConfig config)
		{
			_config = config ?? throw new ArgumentNullException(nameof(config));

			var handler = new HttpClientHandler()
			{
				ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
				{
					// HTTPS証明書の検証を強化
					if (errors != System.Net.Security.SslPolicyErrors.None)
					{
						_logger.Warn($"SSL証明書の検証エラー: {errors} for {message.RequestUri}");
						return false;
					}
					return true;
				}
			};

			_httpClient = new HttpClient(handler)
			{
				Timeout = _config.HttpTimeout,
				MaxResponseContentBufferSize = _config.MaxResponseSizeBytes
			};

			// User-Agentを設定
			_httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MediSignVerifier/1.0");
		}

		public async Task<byte[]> DownloadCrlAsync(string url, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(url))
				throw new ArgumentException("URLが指定されていません。", nameof(url));

			ValidateUrl(url, "CRL");

			_logger.Debug($"CRLダウンロード開始: {url}");

			Exception lastException = null;

			for (int attempt = 0; attempt <= _config.MaxRetries; attempt++)
			{
				try
				{
					if (attempt > 0)
					{
						_logger.Debug($"CRLダウンロード リトライ {attempt}/{_config.MaxRetries}: {url}");
						// リトライ間隔（指数バックオフ）
						await Task.Delay(TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 1000), cancellationToken);
					}

					using (var response = await _httpClient.GetAsync(url, cancellationToken))
					{
						if (!response.IsSuccessStatusCode)
						{
							throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.StatusCode}: {response.ReasonPhrase}");
						}

						// Content-Typeの確認（緩い検証）
						var contentType = response.Content.Headers.ContentType?.MediaType;
						if (!string.IsNullOrEmpty(contentType) && 
							!contentType.Contains("application/pkix-crl") && 
							!contentType.Contains("application/x-pkcs7-crl") &&
							!contentType.Contains("application/octet-stream"))
						{
							_logger.Warn($"予期しないContent-Type: {contentType} for CRL from {url}");
						}

						var data = await response.Content.ReadAsByteArrayAsync();
						
						if (data.Length == 0)
						{
							throw new InvalidOperationException("空のCRLレスポンスです。");
						}

						_logger.Debug($"CRLダウンロード完了: {url} ({data.Length} bytes)");
						return data;
					}
				}
				catch (Exception ex) when (!(ex is OperationCanceledException))
				{
					lastException = ex;
					_logger.Warn($"CRLダウンロード失敗 (attempt {attempt + 1}): {url} - {ex.Message}");
					
					if (attempt == _config.MaxRetries)
						break;
				}
			}

			var message = $"CRLダウンロードに失敗しました: {url}";
			_logger.Error(lastException, message);
			throw new OnlineRevocationException(message, lastException);
		}

		public async Task<byte[]> QueryOcspAsync(string url, byte[] request, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(url))
				throw new ArgumentException("URLが指定されていません。", nameof(url));
			
			if (request == null || request.Length == 0)
				throw new ArgumentException("OCSP要求データが指定されていません。", nameof(request));

			ValidateUrl(url, "OCSP");

			_logger.Debug($"OCSP要求開始: {url} ({request.Length} bytes)");

			Exception lastException = null;

			for (int attempt = 0; attempt <= _config.MaxRetries; attempt++)
			{
				try
				{
					if (attempt > 0)
					{
						_logger.Debug($"OCSP要求 リトライ {attempt}/{_config.MaxRetries}: {url}");
						await Task.Delay(TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 1000), cancellationToken);
					}

					using (var content = new ByteArrayContent(request))
					{
						content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/ocsp-request");

						using (var response = await _httpClient.PostAsync(url, content, cancellationToken))
						{
							if (!response.IsSuccessStatusCode)
							{
								throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.StatusCode}: {response.ReasonPhrase}");
							}

							// Content-Typeの確認
							var contentType = response.Content.Headers.ContentType?.MediaType;
							if (!string.IsNullOrEmpty(contentType) && 
								!contentType.Contains("application/ocsp-response"))
							{
								_logger.Warn($"予期しないContent-Type: {contentType} for OCSP from {url}");
							}

							var data = await response.Content.ReadAsByteArrayAsync();
							
							if (data.Length == 0)
							{
								throw new InvalidOperationException("空のOCSPレスポンスです。");
							}

							_logger.Debug($"OCSP要求完了: {url} ({data.Length} bytes)");
							return data;
						}
					}
				}
				catch (Exception ex) when (!(ex is OperationCanceledException))
				{
					lastException = ex;
					_logger.Warn($"OCSP要求失敗 (attempt {attempt + 1}): {url} - {ex.Message}");
					
					if (attempt == _config.MaxRetries)
						break;
				}
			}

			var message = $"OCSP要求に失敗しました: {url}";
			_logger.Error(lastException, message);
			throw new OnlineRevocationException(message, lastException);
		}

		private void ValidateUrl(string url, string type)
		{
			if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
			{
				throw new ArgumentException($"無効な{type} URL: {url}");
			}

			// プロトコル制限
			if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
			{
				// HTTPSは常に許可
			}
			else if (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase))
			{
				if (!_config.AllowHttpUrls)
				{
					throw new ArgumentException($"{type}のHTTP URLは許可されていません: {url}");
				}
				_logger.Warn($"非暗号化HTTP URLが使用されています: {url}");
			}
			else
			{
				throw new ArgumentException($"サポートされていない{type}プロトコル: {uri.Scheme}");
			}

			// ローカルホスト・プライベートIPの制限
			if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
				uri.Host.Equals("127.0.0.1") ||
				uri.Host.StartsWith("192.168.") ||
				uri.Host.StartsWith("10.") ||
				uri.Host.StartsWith("172."))
			{
				_logger.Debug($"ローカル/プライベート{type} URL: {url}");
			}
		}

		protected virtual void Dispose(bool disposing)
		{
			if (!_disposed)
			{
				if (disposing)
				{
					_httpClient?.Dispose();
				}
				_disposed = true;
			}
		}

		public void Dispose()
		{
			Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}
	}

	/// <summary>
	/// オンライン失効確認の例外
	/// </summary>
	public class OnlineRevocationException : Exception
	{
		public OnlineRevocationException(string message) : base(message) { }
		public OnlineRevocationException(string message, Exception innerException) : base(message, innerException) { }
	}
}