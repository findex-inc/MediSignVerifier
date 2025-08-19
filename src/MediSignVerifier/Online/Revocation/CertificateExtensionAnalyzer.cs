using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// 証明書拡張から失効確認情報を解析するクラス
	/// </summary>
	internal class CertificateExtensionAnalyzer
	{
		private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

		/// <summary>
		/// 証明書からCRL Distribution PointのURLを取得します。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		/// <returns>CRL Distribution PointのURL一覧</returns>
		public IEnumerable<string> GetCrlDistributionPointUrls(X509Certificate cert)
		{
			if (cert == null)
				throw new ArgumentNullException(nameof(cert));

			var urls = new List<string>();

			try
			{
				// CRL Distribution Points拡張を取得
				var crlDistExtension = cert.GetExtensionValue(X509Extensions.CrlDistributionPoints);
				if (crlDistExtension == null)
				{
					_logger.Debug($"証明書にCRL Distribution Points拡張がありません: {cert.SubjectDN}");
					return urls;
				}

				// CrlDistPointオブジェクトを作成
				var crlDistPoint = CrlDistPoint.GetInstance(X509ExtensionUtilities.FromExtensionValue(crlDistExtension));
				if (crlDistPoint?.GetDistributionPoints() == null)
				{
					_logger.Debug($"CRL Distribution Pointsが空です: {cert.SubjectDN}");
					return urls;
				}

				// 各Distribution Pointを処理
				foreach (var dp in crlDistPoint.GetDistributionPoints())
				{
					if (dp.DistributionPointName != null)
					{
						var fullName = GeneralNames.GetInstance(dp.DistributionPointName.Name);
						if (fullName?.GetNames() != null)
						{
							foreach (var name in fullName.GetNames())
							{
								if (name.TagNo == GeneralName.UniformResourceIdentifier)
								{
									var url = name.Name.ToString();
									if (IsValidUrl(url))
									{
										_logger.Debug($"CRL Distribution Point URL: {url}");
										urls.Add(url);
									}
								}
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"CRL Distribution Points解析エラー: {cert.SubjectDN}");
			}

			return urls;
		}

		/// <summary>
		/// 証明書からAuthority Information Access (AIA)のOCSP URLを取得します。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		/// <returns>OCSP URLの一覧</returns>
		public IEnumerable<string> GetOcspUrls(X509Certificate cert)
		{
			if (cert == null)
				throw new ArgumentNullException(nameof(cert));

			var urls = new List<string>();

			try
			{
				// Authority Information Access拡張を取得
				var aiaExtension = cert.GetExtensionValue(X509Extensions.AuthorityInfoAccess);
				if (aiaExtension == null)
				{
					_logger.Debug($"証明書にAuthority Information Access拡張がありません: {cert.SubjectDN}");
					return urls;
				}

				// AuthorityInformationAccessオブジェクトを作成
				var aia = AuthorityInformationAccess.GetInstance(X509ExtensionUtilities.FromExtensionValue(aiaExtension));
				if (aia?.GetAccessDescriptions() == null)
				{
					_logger.Debug($"Authority Information Accessが空です: {cert.SubjectDN}");
					return urls;
				}

				// OCSP URLを検索
				foreach (var accessDescription in aia.GetAccessDescriptions())
				{
					// id-ad-ocsp (1.3.6.1.5.5.7.48.1) をチェック
					if (accessDescription.AccessMethod.Equals(X509ObjectIdentifiers.IdADOcsp))
					{
						var accessLocation = accessDescription.AccessLocation;
						if (accessLocation.TagNo == GeneralName.UniformResourceIdentifier)
						{
							var url = accessLocation.Name.ToString();
							if (IsValidUrl(url))
							{
								_logger.Debug($"OCSP URL from AIA: {url}");
								urls.Add(url);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"Authority Information Access解析エラー: {cert.SubjectDN}");
			}

			return urls;
		}

		/// <summary>
		/// 証明書からAuthority Key Identifierを取得します。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		/// <returns>Authority Key Identifier、取得できない場合はnull</returns>
		public byte[] GetAuthorityKeyIdentifier(X509Certificate cert)
		{
			if (cert == null)
				throw new ArgumentNullException(nameof(cert));

			try
			{
				var akiExtension = cert.GetExtensionValue(X509Extensions.AuthorityKeyIdentifier);
				if (akiExtension == null)
					return null;

				var aki = AuthorityKeyIdentifier.GetInstance(X509ExtensionUtilities.FromExtensionValue(akiExtension));
				return aki?.GetKeyIdentifier();
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"Authority Key Identifier解析エラー: {cert.SubjectDN}");
				return null;
			}
		}

		/// <summary>
		/// 証明書からSubject Key Identifierを取得します。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		/// <returns>Subject Key Identifier、取得できない場合はnull</returns>
		public byte[] GetSubjectKeyIdentifier(X509Certificate cert)
		{
			if (cert == null)
				throw new ArgumentNullException(nameof(cert));

			try
			{
				var skiExtension = cert.GetExtensionValue(X509Extensions.SubjectKeyIdentifier);
				if (skiExtension == null)
					return null;

				var ski = SubjectKeyIdentifier.GetInstance(X509ExtensionUtilities.FromExtensionValue(skiExtension));
				return ski?.GetKeyIdentifier();
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"Subject Key Identifier解析エラー: {cert.SubjectDN}");
				return null;
			}
		}

		/// <summary>
		/// URLの妥当性を検証します。
		/// </summary>
		/// <param name="url">検証するURL</param>
		/// <returns>妥当なURLの場合true</returns>
		private bool IsValidUrl(string url)
		{
			if (string.IsNullOrWhiteSpace(url))
				return false;

			if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
				return false;

			// HTTP/HTTPSのみ許可
			return uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
				   uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// 証明書の拡張情報をログ出力します（デバッグ用）。
		/// </summary>
		/// <param name="cert">対象の証明書</param>
		public void LogCertificateExtensions(X509Certificate cert)
		{
			if (cert == null || !_logger.IsDebugEnabled)
				return;

			try
			{
				_logger.Debug($"=== 証明書拡張情報 ===");
				_logger.Debug($"Subject: {cert.SubjectDN}");
				_logger.Debug($"Issuer: {cert.IssuerDN}");

				if (cert.GetCriticalExtensionOids() != null)
				{
					_logger.Debug($"Critical Extensions: {string.Join(", ", cert.GetCriticalExtensionOids())}");
				}

				if (cert.GetNonCriticalExtensionOids() != null)
				{
					_logger.Debug($"Non-Critical Extensions: {string.Join(", ", cert.GetNonCriticalExtensionOids())}");
				}

				// CRL Distribution Points
				var crlUrls = GetCrlDistributionPointUrls(cert).ToList();
				if (crlUrls.Any())
				{
					_logger.Debug($"CRL URLs: {string.Join(", ", crlUrls)}");
				}

				// OCSP URLs
				var ocspUrls = GetOcspUrls(cert).ToList();
				if (ocspUrls.Any())
				{
					_logger.Debug($"OCSP URLs: {string.Join(", ", ocspUrls)}");
				}

				// Key Identifiers
				var aki = GetAuthorityKeyIdentifier(cert);
				if (aki != null)
				{
					_logger.Debug($"Authority Key Identifier: {Convert.ToBase64String(aki)}");
				}

				var ski = GetSubjectKeyIdentifier(cert);
				if (ski != null)
				{
					_logger.Debug($"Subject Key Identifier: {Convert.ToBase64String(ski)}");
				}

				_logger.Debug($"========================");
			}
			catch (Exception ex)
			{
				_logger.Warn(ex, $"証明書拡張情報のログ出力エラー: {cert.SubjectDN}");
			}
		}
	}
}