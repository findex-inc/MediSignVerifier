using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Org.BouncyCastle.X509;
using SignatureVerifier.Data.BouncyCastle;
using SignatureVerifier.Online.Configuration;
using SignatureVerifier.Online.Http;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// CRLをオンラインでダウンロードするクラス
	/// </summary>
	internal class CrlDownloader : IDisposable
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		private readonly IRevocationHttpClient _httpClient;
		private readonly OnlineRevocationConfig _config;
		private readonly CertificateExtensionAnalyzer _extensionAnalyzer;
		
		// CRLキャッシュ (URL -> CRLデータとタイムスタンプ)
		private readonly ConcurrentDictionary<string, CachedCrl> _crlCache;
		private bool _disposed = false;

		public CrlDownloader(IRevocationHttpClient httpClient, OnlineRevocationConfig config)
		{
			_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
			_config = config ?? throw new ArgumentNullException(nameof(config));
			_extensionAnalyzer = new CertificateExtensionAnalyzer();
			_crlCache = new ConcurrentDictionary<string, CachedCrl>();
		}

		/// <summary>
		/// 指定された証明書のCRLをダウンロードします。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>ダウンロードしたCRLの一覧</returns>
		public async Task<IEnumerable<X509Crl>> DownloadCrlsAsync(
			X509Certificate cert, 
			CancellationToken cancellationToken = default)
		{
			if (cert == null)
				throw new ArgumentNullException(nameof(cert));

			_logger.Debug($"CRLダウンロード開始: {cert.SubjectDN}");

			// CRL Distribution Point URLを取得
			var urls = _extensionAnalyzer.GetCrlDistributionPointUrls(cert).ToList();
			
			if (!urls.Any())
			{
				_logger.Debug($"CRL Distribution Point URLが見つかりません: {cert.SubjectDN}");
				return Enumerable.Empty<X509Crl>();
			}

			var downloadTasks = urls.Select(url => DownloadCrlFromUrlAsync(url, cancellationToken));
			var results = await Task.WhenAll(downloadTasks);

			var crls = results.Where(crl => crl != null).ToList();

			_logger.Debug($"CRLダウンロード完了: {cert.SubjectDN} - {crls.Count}/{urls.Count} 成功");

			return crls;
		}

		/// <summary>
		/// 指定されたURLからCRLをダウンロードします。
		/// </summary>
		/// <param name="url">CRL URL</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>ダウンロードしたCRL、失敗した場合はnull</returns>
		private async Task<X509Crl> DownloadCrlFromUrlAsync(string url, CancellationToken cancellationToken)
		{
			try
			{
				// キャッシュをチェック
				if (_crlCache.TryGetValue(url, out var cached) && !cached.IsExpired(_config.CacheDuration))
				{
					_logger.Debug($"キャッシュからCRLを取得: {url}");
					return cached.Crl;
				}

				// CRLをダウンロード
				var data = await _httpClient.DownloadCrlAsync(url, cancellationToken);
				
				// CRLをパース
				var crl = data.ToX509Crl();
				
				// 有効性を基本チェック
				ValidateCrl(crl, url);

				// キャッシュに保存
				_crlCache.AddOrUpdate(url, 
					new CachedCrl(crl, DateTime.UtcNow), 
					(key, oldValue) => new CachedCrl(crl, DateTime.UtcNow));

				_logger.Info($"CRLダウンロード成功: {url} (Issuer: {crl.IssuerDN})");
				return crl;
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"CRLダウンロード失敗: {url}");
				
				// キャッシュに失敗情報も保存（重複リクエスト回避）
				_crlCache.AddOrUpdate(url, 
					new CachedCrl(null, DateTime.UtcNow), 
					(key, oldValue) => new CachedCrl(null, DateTime.UtcNow));

				return null;
			}
		}

		/// <summary>
		/// CRLの基本的な有効性をチェックします。
		/// </summary>
		/// <param name="crl">チェック対象のCRL</param>
		/// <param name="url">CRLのURL（ログ用）</param>
		private void ValidateCrl(X509Crl crl, string url)
		{
			if (crl == null)
				throw new ArgumentException("CRLがnullです。");

			// 有効期間のチェック
			var now = DateTime.UtcNow;
			
			if (crl.ThisUpdate > now.AddMinutes(5)) // 5分の誤差許容
			{
				_logger.Warn($"CRLのThisUpdateが未来の時刻です: {url} - ThisUpdate: {crl.ThisUpdate}");
			}

			if (crl.NextUpdate != null && crl.NextUpdate.Value < now)
			{
				_logger.Warn($"CRLの有効期限が切れています: {url} - NextUpdate: {crl.NextUpdate.Value}");
			}

			// サイズチェック（極端に大きなCRLの警告）
			try
			{
				var revokedCount = crl.GetRevokedCertificates()?.Count ?? 0;
				if (revokedCount > 10000) // 1万件を超える失効証明書
				{
					_logger.Warn($"非常に大きなCRLです: {url} - 失効証明書数: {revokedCount}");
				}
				else
				{
					_logger.Debug($"CRL情報: {url} - 失効証明書数: {revokedCount}, NextUpdate: {crl.NextUpdate}");
				}
			}
			catch (Exception ex)
			{
				_logger.Debug(ex, $"CRL情報の取得に失敗（動作に問題なし）: {url}");
			}
		}

		/// <summary>
		/// キャッシュをクリアします。
		/// </summary>
		public void ClearCache()
		{
			_logger.Debug("CRLキャッシュをクリア");
			_crlCache.Clear();
		}

		/// <summary>
		/// 期限切れのキャッシュエントリを削除します。
		/// </summary>
		public void CleanupExpiredCache()
		{
			var expiredKeys = _crlCache
				.Where(kvp => kvp.Value.IsExpired(_config.CacheDuration))
				.Select(kvp => kvp.Key)
				.ToList();

			foreach (var key in expiredKeys)
			{
				_crlCache.TryRemove(key, out _);
			}

			if (expiredKeys.Any())
			{
				_logger.Debug($"期限切れCRLキャッシュを削除: {expiredKeys.Count} 件");
			}
		}

		/// <summary>
		/// キャッシュ統計を取得します。
		/// </summary>
		/// <returns>キャッシュ統計</returns>
		public CacheStatistics GetCacheStatistics()
		{
			var now = DateTime.UtcNow;
			var entries = _crlCache.ToList();
			
			var validEntries = entries.Where(kvp => !kvp.Value.IsExpired(_config.CacheDuration) && kvp.Value.Crl != null).Count();
			var expiredEntries = entries.Where(kvp => kvp.Value.IsExpired(_config.CacheDuration)).Count();
			var failedEntries = entries.Where(kvp => !kvp.Value.IsExpired(_config.CacheDuration) && kvp.Value.Crl == null).Count();

			return new CacheStatistics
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
		/// CRLキャッシュエントリ
		/// </summary>
		private class CachedCrl
		{
			public X509Crl Crl { get; }
			public DateTime CachedAt { get; }

			public CachedCrl(X509Crl crl, DateTime cachedAt)
			{
				Crl = crl;
				CachedAt = cachedAt;
			}

			public bool IsExpired(TimeSpan maxAge)
			{
				return DateTime.UtcNow - CachedAt > maxAge;
			}
		}

		/// <summary>
		/// キャッシュ統計情報
		/// </summary>
		public class CacheStatistics
		{
			public int TotalEntries { get; set; }
			public int ValidEntries { get; set; }
			public int ExpiredEntries { get; set; }
			public int FailedEntries { get; set; }
		}
	}
}