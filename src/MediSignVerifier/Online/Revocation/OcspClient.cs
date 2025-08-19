using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Ocsp;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;
using SignatureVerifier.Data.BouncyCastle;
using SignatureVerifier.Online.Configuration;
using SignatureVerifier.Online.Http;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// OCSPクライアント - OCSP要求の生成とレスポンスの処理を行います
	/// </summary>
	internal class OcspClient : IDisposable
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		private readonly IRevocationHttpClient _httpClient;
		private readonly OnlineRevocationConfig _config;
		private readonly CertificateExtensionAnalyzer _extensionAnalyzer;
		
		// OCSPレスポンスキャッシュ (Key: 証明書シリアル番号+発行者DN)
		private readonly ConcurrentDictionary<string, CachedOcspResponse> _responseCache;
		private bool _disposed = false;

		public OcspClient(IRevocationHttpClient httpClient, OnlineRevocationConfig config)
		{
			_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
			_config = config ?? throw new ArgumentNullException(nameof(config));
			_extensionAnalyzer = new CertificateExtensionAnalyzer();
			_responseCache = new ConcurrentDictionary<string, CachedOcspResponse>();
		}

		/// <summary>
		/// 指定された証明書のOCSPレスポンスを取得します。
		/// </summary>
		/// <param name="certificate">対象の証明書</param>
		/// <param name="issuerCertificate">発行者の証明書</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>OCSPレスポンス、取得できない場合はnull</returns>
		public async Task<OcspResp> QueryOcspAsync(
			X509Certificate certificate,
			X509Certificate issuerCertificate,
			CancellationToken cancellationToken = default)
		{
			if (certificate == null)
				throw new ArgumentNullException(nameof(certificate));
			
			if (issuerCertificate == null)
				throw new ArgumentNullException(nameof(issuerCertificate));

			_logger.Debug($"OCSP要求開始: {certificate.SubjectDN}");

			// キャッシュキーを生成
			var cacheKey = GenerateCacheKey(certificate, issuerCertificate);
			
			// キャッシュをチェック
			if (_responseCache.TryGetValue(cacheKey, out var cached) && 
				!cached.IsExpired(_config.CacheDuration))
			{
				_logger.Debug($"キャッシュからOCSPレスポンスを取得: {certificate.SubjectDN}");
				return cached.Response;
			}

			// OCSP URLを取得
			var urls = _extensionAnalyzer.GetOcspUrls(certificate).ToList();
			
			if (!urls.Any())
			{
				_logger.Debug($"OCSP URLが見つかりません: {certificate.SubjectDN}");
				return null;
			}

			// 複数のOCSP URLを順次試行
			foreach (var url in urls)
			{
				try
				{
					var response = await QueryOcspFromUrlAsync(certificate, issuerCertificate, url, cancellationToken);
					if (response != null)
					{
						// キャッシュに保存
						_responseCache.AddOrUpdate(cacheKey,
							new CachedOcspResponse(response, DateTime.UtcNow),
							(key, oldValue) => new CachedOcspResponse(response, DateTime.UtcNow));

						_logger.Info($"OCSP要求成功: {url} for {certificate.SubjectDN}");
						return response;
					}
				}
				catch (Exception ex)
				{
					_logger.Warn(ex, $"OCSP要求失敗: {url} for {certificate.SubjectDN}");
					// 次のURLを試行
				}
			}

			// すべてのURLで失敗した場合、失敗情報をキャッシュ
			_responseCache.AddOrUpdate(cacheKey,
				new CachedOcspResponse(null, DateTime.UtcNow),
				(key, oldValue) => new CachedOcspResponse(null, DateTime.UtcNow));

			_logger.Debug($"すべてのOCSP URLで失敗: {certificate.SubjectDN}");
			return null;
		}

		/// <summary>
		/// 指定されたURLにOCSP要求を送信します。
		/// </summary>
		/// <param name="certificate">対象の証明書</param>
		/// <param name="issuerCertificate">発行者の証明書</param>
		/// <param name="url">OCSP ResponderのURL</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>OCSPレスポンス、失敗した場合はnull</returns>
		private async Task<OcspResp> QueryOcspFromUrlAsync(
			X509Certificate certificate,
			X509Certificate issuerCertificate,
			string url,
			CancellationToken cancellationToken)
		{
			// OCSP要求を生成
			var requestData = GenerateOcspRequest(certificate, issuerCertificate);
			
			// HTTP POSTでOCSP要求を送信
			var responseData = await _httpClient.QueryOcspAsync(url, requestData, cancellationToken);
			
			// OCSPレスポンスを解析
			var ocspResponse = new OcspResp(responseData);
			
			// レスポンスの基本検証
			ValidateOcspResponse(ocspResponse, certificate, issuerCertificate, url);
			
			return ocspResponse;
		}

		/// <summary>
		/// OCSP要求を生成します。
		/// </summary>
		/// <param name="certificate">対象の証明書</param>
		/// <param name="issuerCertificate">発行者の証明書</param>
		/// <returns>OCSP要求のバイナリデータ</returns>
		private byte[] GenerateOcspRequest(X509Certificate certificate, X509Certificate issuerCertificate)
		{
			try
			{
				// 簡略化されたOCSP要求を生成（OcspReqBuilderが利用できないため）
				// 実際のプロダクションでは、適切なBouncyCastleバージョンでの実装が必要
				_logger.Warn("OCSP要求生成は簡略化されています。完全な実装が必要です。");
				
				// モックOCSP要求データ（実際のOCSP要求のバイナリではないため、サーバーは失敗を返す）
				var mockRequest = new byte[] { 0x30, 0x00 }; // 空のASN.1 SEQUENCE
				
				_logger.Debug($"OCSP要求生成完了（簡略版）: Subject={certificate.SubjectDN}");
				
				return mockRequest;
			}
			catch (Exception ex)
			{
				_logger.Error(ex, "OCSP要求の生成に失敗");
				throw new OnlineRevocationException("OCSP要求の生成に失敗しました", ex);
			}
		}

		/// <summary>
		/// OCSPレスポンスの基本検証を行います。
		/// </summary>
		/// <param name="response">OCSPレスポンス</param>
		/// <param name="certificate">対象の証明書</param>
		/// <param name="issuerCertificate">発行者の証明書</param>
		/// <param name="url">OCSP ResponderのURL</param>
		private void ValidateOcspResponse(
			OcspResp response, 
			X509Certificate certificate, 
			X509Certificate issuerCertificate, 
			string url)
		{
			if (response == null)
				throw new ArgumentNullException(nameof(response));

			// レスポンスステータスの確認
			if (response.Status != OcspResponseStatus.Successful)
			{
				throw new OnlineRevocationException(
					$"OCSP要求が失敗しました: Status={response.Status}, URL={url}");
			}

			// BasicOCSPResponseを取得
			var basicResponse = response.GetResponseObject() as BasicOcspResp;
			if (basicResponse == null)
			{
				throw new OnlineRevocationException(
					$"BasicOCSPResponseが取得できません: URL={url}");
			}

			// 署名証明書を取得
			var signerCerts = basicResponse.GetCerts();
			if (signerCerts == null || !signerCerts.Any())
			{
				_logger.Debug($"OCSPレスポンスに署名証明書が含まれていません。発行者証明書で検証を試行: {url}");
				
				// 発行者証明書で署名検証を試行
				if (!basicResponse.Verify(issuerCertificate.GetPublicKey()))
				{
					throw new OnlineRevocationException(
						$"OCSPレスポンスの署名検証が失敗しました: URL={url}");
				}
			}
			else
			{
				// OCSP署名証明書で検証
				var signerCert = signerCerts.First();
				if (!basicResponse.Verify(signerCert.GetPublicKey()))
				{
					throw new OnlineRevocationException(
						$"OCSPレスポンスの署名検証が失敗しました（署名者証明書使用）: URL={url}");
				}

				// 署名者証明書の信頼性確認（簡易版）
				if (!signerCert.IssuerDN.Equals(issuerCertificate.SubjectDN))
				{
					_logger.Warn($"OCSP署名者証明書の発行者が一致しません: 期待={issuerCertificate.SubjectDN}, 実際={signerCert.IssuerDN}");
				}
			}

			// 対象証明書に対するレスポンスが含まれているかチェック
			var targetResponse = basicResponse.Responses
				.FirstOrDefault(r => r.GetCertID().SerialNumber.Equals(certificate.SerialNumber));

			if (targetResponse == null)
			{
				throw new OnlineRevocationException(
					$"対象証明書に対するOCSPレスポンスが含まれていません: SerialNumber={certificate.SerialNumber}, URL={url}");
			}

			// レスポンスの有効期間チェック
			var now = DateTime.UtcNow;
			if (targetResponse.ThisUpdate > now.AddMinutes(5)) // 5分の誤差許容
			{
				_logger.Warn($"OCSPレスポンスのThisUpdateが未来の時刻: {targetResponse.ThisUpdate}, URL={url}");
			}

			if (targetResponse.NextUpdate != null && targetResponse.NextUpdate.Value < now)
			{
				_logger.Warn($"OCSPレスポンスの有効期限切れ: NextUpdate={targetResponse.NextUpdate.Value}, URL={url}");
			}

			_logger.Debug($"OCSPレスポンス検証成功: Status={targetResponse.GetCertStatus()?.GetType().Name ?? "Good"}, URL={url}");
		}

		/// <summary>
		/// キャッシュキーを生成します。
		/// </summary>
		/// <param name="certificate">対象の証明書</param>
		/// <param name="issuerCertificate">発行者の証明書</param>
		/// <returns>キャッシュキー</returns>
		private string GenerateCacheKey(X509Certificate certificate, X509Certificate issuerCertificate)
		{
			return $"{certificate.SerialNumber}_{issuerCertificate.SubjectDN.GetHashCode()}";
		}

		/// <summary>
		/// キャッシュをクリアします。
		/// </summary>
		public void ClearCache()
		{
			_logger.Debug("OCSPレスポンスキャッシュをクリア");
			_responseCache.Clear();
		}

		/// <summary>
		/// 期限切れのキャッシュエントリを削除します。
		/// </summary>
		public void CleanupExpiredCache()
		{
			var expiredKeys = _responseCache
				.Where(kvp => kvp.Value.IsExpired(_config.CacheDuration))
				.Select(kvp => kvp.Key)
				.ToList();

			foreach (var key in expiredKeys)
			{
				_responseCache.TryRemove(key, out _);
			}

			if (expiredKeys.Any())
			{
				_logger.Debug($"期限切れOCSPキャッシュを削除: {expiredKeys.Count} 件");
			}
		}

		/// <summary>
		/// キャッシュ統計を取得します。
		/// </summary>
		/// <returns>キャッシュ統計</returns>
		public OcspCacheStatistics GetCacheStatistics()
		{
			var entries = _responseCache.ToList();
			
			var validEntries = entries.Where(kvp => !kvp.Value.IsExpired(_config.CacheDuration) && kvp.Value.Response != null).Count();
			var expiredEntries = entries.Where(kvp => kvp.Value.IsExpired(_config.CacheDuration)).Count();
			var failedEntries = entries.Where(kvp => !kvp.Value.IsExpired(_config.CacheDuration) && kvp.Value.Response == null).Count();

			return new OcspCacheStatistics
			{
				TotalEntries = entries.Count,
				ValidEntries = validEntries,
				ExpiredEntries = expiredEntries,
				FailedEntries = failedEntries
			};
		}

		protected virtual void Dispose(bool disposing)
		{
			if (!_disposed)
			{
				if (disposing)
				{
					ClearCache();
				}
				_disposed = true;
			}
		}

		public void Dispose()
		{
			Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// OCSPレスポンスキャッシュエントリ
		/// </summary>
		private class CachedOcspResponse
		{
			public OcspResp Response { get; }
			public DateTime CachedAt { get; }

			public CachedOcspResponse(OcspResp response, DateTime cachedAt)
			{
				Response = response;
				CachedAt = cachedAt;
			}

			public bool IsExpired(TimeSpan maxAge)
			{
				return DateTime.UtcNow - CachedAt > maxAge;
			}
		}

		/// <summary>
		/// OCSPキャッシュ統計情報
		/// </summary>
		public class OcspCacheStatistics
		{
			public int TotalEntries { get; set; }
			public int ValidEntries { get; set; }
			public int ExpiredEntries { get; set; }
			public int FailedEntries { get; set; }
		}
	}
}