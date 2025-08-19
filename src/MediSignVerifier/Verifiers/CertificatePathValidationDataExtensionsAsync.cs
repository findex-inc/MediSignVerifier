using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Pkix;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;
using SignatureVerifier.Data;
using SignatureVerifier.Data.BouncyCastle;
using SignatureVerifier.Online.Configuration;
using SignatureVerifier.Online.Revocation;

namespace SignatureVerifier.Verifiers
{
	/// <summary>
	/// 非同期オンライン失効確認を含むCertificatePathValidationData拡張
	/// </summary>
	internal static class CertificatePathValidationDataExtensionsAsync
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		/// <summary>
		/// オンライン失効確認を含む非同期証明書パス検証を実行します。
		/// </summary>
		/// <param name="validationData">検証データ</param>
		/// <param name="validDate">検証日時</param>
		/// <param name="targetCert">対象証明書</param>
		/// <param name="config">検証設定</param>
		/// <param name="checker">追加のパスチェッカー</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>検証完了タスク</returns>
		public static async Task ValidateAsync(
			this CertificatePathValidationData validationData,
			DateTime validDate,
			CertificateData targetCert,
			VerificationConfig config,
			PkixCertPathChecker checker = null,
			CancellationToken cancellationToken = default)
		{
			if (validationData == null)
				throw new ArgumentNullException(nameof(validationData));
			
			if (targetCert == null)
				throw new ArgumentNullException(nameof(targetCert));
			
			if (config == null)
				throw new ArgumentNullException(nameof(config));

			// オンライン失効確認が有効な場合
			if (config.OnlineRevocation?.Enabled == true)
			{
				_logger.Debug("オンライン失効確認を含む証明書パス検証を実行");

				// オンラインデータで強化
				var enhancedData = await EnhanceWithOnlineRevocationDataAsync(
					validationData, targetCert, config.OnlineRevocation, cancellationToken);

				// 強化されたデータで検証実行
				enhancedData.Validate(validDate, targetCert, config, checker);
			}
			else
			{
				// 従来の検証を実行
				validationData.Validate(validDate, targetCert, config, checker);
			}
		}

		/// <summary>
		/// オンライン失効確認データで検証データを強化します。
		/// </summary>
		/// <param name="originalData">元の検証データ</param>
		/// <param name="targetCert">対象証明書</param>
		/// <param name="config">オンライン失効確認設定</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>強化された検証データ</returns>
		private static async Task<CertificatePathValidationData> EnhanceWithOnlineRevocationDataAsync(
			CertificatePathValidationData originalData,
			CertificateData targetCert,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken)
		{
			try
			{
				// 対象証明書をX509Certificateに変換
				var certificate = targetCert.Value.ToX509Certificate();
				
				// 発行者証明書を検索
				var issuerCertificate = FindIssuerCertificate(certificate, originalData);

				if (issuerCertificate == null)
				{
					_logger.Warn($"発行者証明書が見つかりません: {certificate.SubjectDN}");
					
					// 発行者なしでもCRL Distribution Pointsから取得を試行
					using (var onlineChecker = new OnlineRevocationChecker(config))
					{
						return await onlineChecker.EnrichWithOnlineDataAsync(
							originalData, certificate, null, config, cancellationToken);
					}
				}

				using (var revocationChecker = new OnlineRevocationChecker(config))
				{
					return await revocationChecker.EnrichWithOnlineDataAsync(
						originalData, certificate, issuerCertificate, config, cancellationToken);
				}
			}
			catch (Exception ex)
			{
				_logger.Error(ex, "オンライン失効確認データの強化に失敗");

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
		/// 検証データから発行者証明書を検索します。
		/// </summary>
		/// <param name="certificate">対象証明書</param>
		/// <param name="validationData">検証データ</param>
		/// <returns>発行者証明書、見つからない場合はnull</returns>
		private static X509Certificate FindIssuerCertificate(
			X509Certificate certificate, 
			CertificatePathValidationData validationData)
		{
			try
			{
				// 検証データから証明書を取得
				var certificates = validationData.Certificates?
					.Select(certData => certData.ToX509Certificate())
					.ToList() ?? new List<X509Certificate>();

				// 発行者DNが一致する証明書を検索
				var issuerCandidates = certificates
					.Where(cert => cert.SubjectDN.Equals(certificate.IssuerDN))
					.ToList();

				if (issuerCandidates.Count == 1)
				{
					return issuerCandidates.First();
				}

				if (issuerCandidates.Count > 1)
				{
					_logger.Debug($"複数の発行者候補が見つかりました: {certificate.IssuerDN}");

					// Authority Key Identifierで絞り込み
					var targetAki = GetAuthorityKeyIdentifier(certificate);
					if (targetAki != null)
					{
						foreach (var candidate in issuerCandidates)
						{
							var candidateSki = GetSubjectKeyIdentifier(candidate);
							if (candidateSki != null && targetAki.SequenceEqual(candidateSki))
							{
								_logger.Debug("Authority/Subject Key Identifierの一致で発行者を特定");
								return candidate;
							}
						}
					}

					// 署名検証で確認
					foreach (var candidate in issuerCandidates)
					{
						try
						{
							certificate.Verify(candidate.GetPublicKey());
							_logger.Debug("署名検証で発行者を特定");
							return candidate;
						}
						catch
						{
							// 次の候補を試行
						}
					}

					// 特定できない場合は最初の候補を返す
					_logger.Warn($"発行者証明書を一意に特定できません。最初の候補を使用: {issuerCandidates.First().SubjectDN}");
					return issuerCandidates.First();
				}

				_logger.Debug($"発行者証明書が見つかりません: {certificate.IssuerDN}");
				return null;
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"発行者証明書の検索中にエラー: {certificate.SubjectDN}");
				return null;
			}
		}

		/// <summary>
		/// Authority Key Identifierを取得します。
		/// </summary>
		private static byte[] GetAuthorityKeyIdentifier(X509Certificate certificate)
		{
			try
			{
				var akiExtension = certificate.GetExtensionValue(X509Extensions.AuthorityKeyIdentifier);
				if (akiExtension == null)
					return null;

				var aki = AuthorityKeyIdentifier.GetInstance(
					X509ExtensionUtilities.FromExtensionValue(akiExtension));
				return aki?.GetKeyIdentifier();
			}
			catch (Exception ex)
			{
				_logger.Debug(ex, "Authority Key Identifier取得エラー");
				return null;
			}
		}

		/// <summary>
		/// Subject Key Identifierを取得します。
		/// </summary>
		private static byte[] GetSubjectKeyIdentifier(X509Certificate certificate)
		{
			try
			{
				var skiExtension = certificate.GetExtensionValue(X509Extensions.SubjectKeyIdentifier);
				if (skiExtension == null)
					return null;

				var ski = SubjectKeyIdentifier.GetInstance(
					X509ExtensionUtilities.FromExtensionValue(skiExtension));
				return ski?.GetKeyIdentifier();
			}
			catch (Exception ex)
			{
				_logger.Debug(ex, "Subject Key Identifier取得エラー");
				return null;
			}
		}

		/// <summary>
		/// 証明書チェーン全体のオンライン失効確認を実行します。
		/// </summary>
		/// <param name="validationData">検証データ</param>
		/// <param name="certificateChain">証明書チェーン</param>
		/// <param name="validDate">検証日時</param>
		/// <param name="config">検証設定</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>検証完了タスク</returns>
		public static async Task ValidateChainAsync(
			CertificatePathValidationData validationData,
			IList<X509Certificate> certificateChain,
			DateTime validDate,
			VerificationConfig config,
			CancellationToken cancellationToken = default)
		{
			if (validationData == null)
				throw new ArgumentNullException(nameof(validationData));
			
			if (certificateChain == null || !certificateChain.Any())
				throw new ArgumentException("証明書チェーンが空です", nameof(certificateChain));
			
			if (config == null)
				throw new ArgumentNullException(nameof(config));

			if (config.OnlineRevocation?.Enabled == true)
			{
				_logger.Debug("証明書チェーン全体のオンライン失効確認を実行");

				// チェーン全体のオンラインデータで強化
				var enhancedData = await validationData.EnrichWithOnlineDataForChainAsync(
					certificateChain, config.OnlineRevocation, cancellationToken);

				// 各証明書について検証を実行
				for (int i = 0; i < certificateChain.Count - 1; i++) // 最後の証明書（ルートCA）は除く
				{
					var cert = certificateChain[i];
					var certData = new CertificateData("ChainCert", cert.GetEncoded());
					
					enhancedData.Validate(validDate, certData, config);
				}
			}
			else
			{
				// 従来の検証を実行
				foreach (var cert in certificateChain.Take(certificateChain.Count - 1))
				{
					var certData = new CertificateData("ChainCert", cert.GetEncoded());
					validationData.Validate(validDate, certData, config);
				}
			}
		}
	}
}