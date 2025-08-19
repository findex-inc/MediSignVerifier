using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Org.BouncyCastle.X509;
using SignatureVerifier.Data;
using SignatureVerifier.Online.Configuration;
using SignatureVerifier.Online.Http;
using SignatureVerifier.Verifiers;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// オンライン失効確認のメインチェッカー
	/// </summary>
	internal class OnlineRevocationChecker : IOnlineRevocationChecker, IDisposable
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		private readonly IRevocationHttpClient _httpClient;
		private readonly CrlDownloader _crlDownloader;
		private readonly OcspClient _ocspClient;
		private readonly CertificateExtensionAnalyzer _extensionAnalyzer;
		private bool _disposed = false;

		public OnlineRevocationChecker(OnlineRevocationConfig config)
		{
			if (config == null)
				throw new ArgumentNullException(nameof(config));

			_httpClient = new RevocationHttpClient(config);
			_crlDownloader = new CrlDownloader(_httpClient, config);
			_ocspClient = new OcspClient(_httpClient, config);
			_extensionAnalyzer = new CertificateExtensionAnalyzer();

			_logger.Debug("OnlineRevocationChecker初期化完了");
		}

		/// <summary>
		/// オンライン失効確認データで既存の検証データを強化します。
		/// </summary>
		public async Task<CertificatePathValidationData> EnrichWithOnlineDataAsync(
			CertificatePathValidationData originalData,
			X509Certificate certificate,
			X509Certificate issuer,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken = default)
		{
			if (originalData == null)
				throw new ArgumentNullException(nameof(originalData));
			
			if (certificate == null)
				throw new ArgumentNullException(nameof(certificate));
			
			if (config == null)
				throw new ArgumentNullException(nameof(config));

			if (!config.Enabled)
			{
				_logger.Debug("オンライン失効確認が無効化されています");
				return originalData;
			}

			_logger.Debug($"オンライン失効確認開始: {certificate.SubjectDN}");

			// 証明書拡張情報をログ出力（デバッグモード時）
			if (_logger.IsDebugEnabled)
			{
				_extensionAnalyzer.LogCertificateExtensions(certificate);
			}

			try
			{
				// 既存データの収集
				var existingCrls = originalData.Crls?.ToList() ?? new List<byte[]>();
				var existingOcsps = originalData.Ocsps?.ToList() ?? new List<byte[]>();

				// オンラインデータ取得計画を立てる
				var revocationPlan = CreateRevocationPlan(certificate, issuer, config);

				_logger.Debug($"失効確認プラン: OCSP優先={revocationPlan.PreferOcsp}, " +
					$"CRL URLs={revocationPlan.CrlUrls.Count}, OCSP URLs={revocationPlan.OcspUrls.Count}");

				// 並列取得タスクを準備
				var tasks = new List<Task>();
				var onlineCrls = new List<byte[]>();
				var onlineOcsps = new List<byte[]>();

				// OCSP取得タスク
				if (revocationPlan.OcspUrls.Any() && issuer != null)
				{
					var ocspTask = GetOnlineOcspAsync(certificate, issuer, cancellationToken)
						.ContinueWith(t =>
						{
							if (t.Result != null)
							{
								lock (onlineOcsps)
								{
									onlineOcsps.Add(t.Result.GetEncoded());
								}
							}
						}, cancellationToken);
					
					tasks.Add(ocspTask);
				}

				// CRL取得タスク（OCSP優先でない場合、またはOCSPが利用できない場合）
				if (revocationPlan.CrlUrls.Any() && (!revocationPlan.PreferOcsp || !revocationPlan.OcspUrls.Any()))
				{
					var crlTask = GetOnlineCrlsAsync(certificate, cancellationToken)
						.ContinueWith(t =>
						{
							lock (onlineCrls)
							{
								onlineCrls.AddRange(t.Result);
							}
						}, cancellationToken);
					
					tasks.Add(crlTask);
				}

				// すべてのタスクを並列実行
				if (tasks.Any())
				{
					await Task.WhenAll(tasks);
				}

				// データをマージ
				var combinedCrls = existingCrls.Concat(onlineCrls).ToList();
				var combinedOcsps = existingOcsps.Concat(onlineOcsps).ToList();

				// 強化されたデータで新しいCertificatePathValidationDataを作成
				var enhancedData = new CertificatePathValidationData(
					originalData.Source + "+Online",
					originalData.Certificates,
					combinedCrls,
					combinedOcsps);

				_logger.Info($"オンライン失効確認完了: {certificate.SubjectDN} " +
					$"- CRL追加={onlineCrls.Count}, OCSP追加={onlineOcsps.Count}");

				return enhancedData;
			}
			catch (Exception ex)
			{
				_logger.Error(ex, $"オンライン失効確認でエラーが発生: {certificate.SubjectDN}");

				// エラー処理設定に応じた動作
				if (config.OnFailure == OnlineFailureBehavior.ThrowException)
					throw;
				else if (config.OnFailure == OnlineFailureBehavior.TreatAsInvalid)
					throw new CertificatePathValidationException(
						VerificationStatus.INVALID, 
						$"オンライン失効確認に失敗しました: {ex.Message}", ex);
				else
					return originalData;
			}
		}

		/// <summary>
		/// 失効確認プランを作成します。
		/// </summary>
		/// <param name="certificate">対象証明書</param>
		/// <param name="issuer">発行者証明書</param>
		/// <param name="config">設定</param>
		/// <returns>失効確認プラン</returns>
		private RevocationPlan CreateRevocationPlan(
			X509Certificate certificate, 
			X509Certificate issuer, 
			OnlineRevocationConfig config)
		{
			var crlUrls = _extensionAnalyzer.GetCrlDistributionPointUrls(certificate).ToList();
			var ocspUrls = _extensionAnalyzer.GetOcspUrls(certificate).ToList();

			return new RevocationPlan
			{
				PreferOcsp = config.PreferOcsp && ocspUrls.Any() && issuer != null,
				CrlUrls = crlUrls,
				OcspUrls = ocspUrls,
				HasIssuerCertificate = issuer != null
			};
		}

		/// <summary>
		/// オンラインCRLを取得します。
		/// </summary>
		private async Task<IEnumerable<byte[]>> GetOnlineCrlsAsync(
			X509Certificate certificate,
			CancellationToken cancellationToken)
		{
			try
			{
				var crls = await _crlDownloader.DownloadCrlsAsync(certificate, cancellationToken);
				return crls.Select(crl => crl.GetEncoded()).ToList();
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"オンラインCRL取得失敗: {certificate.SubjectDN}");
				return Enumerable.Empty<byte[]>();
			}
		}

		/// <summary>
		/// オンラインOCSPを取得します。
		/// </summary>
		private async Task<Org.BouncyCastle.Ocsp.OcspResp> GetOnlineOcspAsync(
			X509Certificate certificate,
			X509Certificate issuer,
			CancellationToken cancellationToken)
		{
			try
			{
				return await _ocspClient.QueryOcspAsync(certificate, issuer, cancellationToken);
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"オンラインOCSP取得失敗: {certificate.SubjectDN}");
				return null;
			}
		}

		/// <summary>
		/// キャッシュをクリアします。
		/// </summary>
		public void ClearCache()
		{
			_logger.Debug("オンライン失効確認キャッシュをクリア");
			_crlDownloader?.ClearCache();
			_ocspClient?.ClearCache();
		}

		/// <summary>
		/// 期限切れキャッシュを削除します。
		/// </summary>
		public void CleanupExpiredCache()
		{
			_logger.Debug("期限切れキャッシュをクリーンアップ");
			_crlDownloader?.CleanupExpiredCache();
			_ocspClient?.CleanupExpiredCache();
		}

		/// <summary>
		/// キャッシュ統計を取得します。
		/// </summary>
		/// <returns>キャッシュ統計</returns>
		public OnlineRevocationStatistics GetStatistics()
		{
			var crlStats = _crlDownloader?.GetCacheStatistics() ?? new CrlDownloader.CacheStatistics();
			var ocspStats = _ocspClient?.GetCacheStatistics() ?? new OcspClient.OcspCacheStatistics();

			return new OnlineRevocationStatistics
			{
				CrlCacheEntries = crlStats.TotalEntries,
				CrlValidEntries = crlStats.ValidEntries,
				CrlExpiredEntries = crlStats.ExpiredEntries,
				CrlFailedEntries = crlStats.FailedEntries,
				OcspCacheEntries = ocspStats.TotalEntries,
				OcspValidEntries = ocspStats.ValidEntries,
				OcspExpiredEntries = ocspStats.ExpiredEntries,
				OcspFailedEntries = ocspStats.FailedEntries
			};
		}

		protected virtual void Dispose(bool disposing)
		{
			if (!_disposed)
			{
				if (disposing)
				{
					_crlDownloader?.Dispose();
					_ocspClient?.Dispose();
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

		/// <summary>
		/// 失効確認プラン
		/// </summary>
		private class RevocationPlan
		{
			public bool PreferOcsp { get; set; }
			public List<string> CrlUrls { get; set; } = new List<string>();
			public List<string> OcspUrls { get; set; } = new List<string>();
			public bool HasIssuerCertificate { get; set; }
		}

		/// <summary>
		/// オンライン失効確認統計情報
		/// </summary>
		public class OnlineRevocationStatistics
		{
			public int CrlCacheEntries { get; set; }
			public int CrlValidEntries { get; set; }
			public int CrlExpiredEntries { get; set; }
			public int CrlFailedEntries { get; set; }
			public int OcspCacheEntries { get; set; }
			public int OcspValidEntries { get; set; }
			public int OcspExpiredEntries { get; set; }
			public int OcspFailedEntries { get; set; }

			public int TotalCacheEntries => CrlCacheEntries + OcspCacheEntries;
			public int TotalValidEntries => CrlValidEntries + OcspValidEntries;
			public int TotalExpiredEntries => CrlExpiredEntries + OcspExpiredEntries;
			public int TotalFailedEntries => CrlFailedEntries + OcspFailedEntries;
		}
	}
}