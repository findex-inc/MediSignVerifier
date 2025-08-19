using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;
using SignatureVerifier.Data;
using SignatureVerifier.Online.Configuration;
using SignatureVerifier.Online.Http;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// オンライン失効確認機能を含むCertificatePathValidationData拡張
	/// </summary>
	internal static class OnlineCertificatePathValidationDataExtensions
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		/// <summary>
		/// オンライン失効確認データでCertificatePathValidationDataを強化します。
		/// </summary>
		/// <param name="originalData">元の検証データ</param>
		/// <param name="certificate">対象証明書</param>
		/// <param name="issuerCertificate">発行者証明書</param>
		/// <param name="config">設定</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>オンラインデータで強化された検証データ</returns>
		public static async Task<CertificatePathValidationData> EnrichWithOnlineDataAsync(
			this CertificatePathValidationData originalData,
			X509Certificate certificate,
			X509Certificate issuerCertificate,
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

			_logger.Debug($"オンライン失効確認データの取得を開始: {certificate.SubjectDN}");

			try
			{
				using (var httpClient = new RevocationHttpClient(config))
				{
				
				// 既存データの収集
				var existingCrls = originalData.Crls?.ToList() ?? new List<byte[]>();
				var existingOcsps = originalData.Ocsps?.ToList() ?? new List<byte[]>();

				// オンラインCRLとOCSPの並列取得
				var crlTask = GetOnlineCrlsAsync(certificate, httpClient, config, cancellationToken);
				var ocspTask = issuerCertificate != null 
					? GetOnlineOcspAsync(certificate, issuerCertificate, httpClient, config, cancellationToken)
					: Task.FromResult<byte[]>(null);

				await Task.WhenAll(crlTask, ocspTask);

				var onlineCrls = await crlTask;
				var onlineOcsp = await ocspTask;

				// CRLデータをマージ
				var combinedCrls = existingCrls.Concat(onlineCrls).ToList();
				
				// OCSPデータをマージ
				var combinedOcsps = existingOcsps.ToList();
				if (onlineOcsp != null)
				{
					combinedOcsps.Add(onlineOcsp);
				}

				// 強化されたデータで新しいCertificatePathValidationDataを作成
				var enhancedData = new CertificatePathValidationData(
					originalData.Source + "+Online",
					originalData.Certificates,
					combinedCrls,
					combinedOcsps);

				var ocspCount = onlineOcsp != null ? 1 : 0;
				_logger.Debug($"オンライン失効確認データの取得完了: CRL追加={onlineCrls.Count()}, OCSP追加={ocspCount}");

				return enhancedData;
				}
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"オンライン失効確認データの取得中にエラーが発生: {certificate.SubjectDN}");

				// エラー処理設定に応じた動作
				if (config.OnFailure == OnlineFailureBehavior.ThrowException)
					throw;
				else if (config.OnFailure == OnlineFailureBehavior.TreatAsInvalid)
					throw;
				else
					return originalData;
			}
		}

		/// <summary>
		/// オンラインCRLを取得します。
		/// </summary>
		private static async Task<IEnumerable<byte[]>> GetOnlineCrlsAsync(
			X509Certificate certificate,
			IRevocationHttpClient httpClient,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken)
		{
			try
			{
				using (var crlDownloader = new CrlDownloader(httpClient, config))
				{
					var crls = await crlDownloader.DownloadCrlsAsync(certificate, cancellationToken);
					
					return crls.Select(crl => crl.GetEncoded()).ToList();
				}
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
		private static async Task<byte[]> GetOnlineOcspAsync(
			X509Certificate certificate,
			X509Certificate issuerCertificate,
			IRevocationHttpClient httpClient,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken)
		{
			try
			{
				using (var ocspClient = new OcspClient(httpClient, config))
				{
					var ocspResp = await ocspClient.QueryOcspAsync(certificate, issuerCertificate, cancellationToken);
					
					return ocspResp?.GetEncoded();
				}
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"オンラインOCSP取得失敗: {certificate.SubjectDN}");
				return null;
			}
		}

		/// <summary>
		/// 証明書チェーン全体のオンライン失効確認データを取得します。
		/// </summary>
		/// <param name="originalData">元の検証データ</param>
		/// <param name="certificateChain">証明書チェーン</param>
		/// <param name="config">設定</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>強化された検証データ</returns>
		public static async Task<CertificatePathValidationData> EnrichWithOnlineDataForChainAsync(
			this CertificatePathValidationData originalData,
			IList<X509Certificate> certificateChain,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken = default)
		{
			if (originalData == null)
				throw new ArgumentNullException(nameof(originalData));
			
			if (certificateChain == null || !certificateChain.Any())
				throw new ArgumentException("証明書チェーンが空です", nameof(certificateChain));
			
			if (config == null)
				throw new ArgumentNullException(nameof(config));

			if (!config.Enabled)
				return originalData;

			var enhancedData = originalData;

			// チェーンの各証明書について順次処理
			for (int i = 0; i < certificateChain.Count - 1; i++) // 最後の証明書（ルートCA）は除く
			{
				var cert = certificateChain[i];
				var issuer = certificateChain[i + 1];

				_logger.Debug($"チェーン証明書のオンライン失効確認: [{i}] {cert.SubjectDN}");

				try
				{
					enhancedData = await enhancedData.EnrichWithOnlineDataAsync(
						cert, issuer, config, cancellationToken);
				}
				catch (Exception ex)
				{
					_logger.Warn(ex, $"チェーン証明書のオンライン失効確認でエラー: [{i}] {cert.SubjectDN}");
					
					if (config.OnFailure == OnlineFailureBehavior.ThrowException)
						throw;
				}
			}

			return enhancedData;
		}
	}
}