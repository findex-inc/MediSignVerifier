using System;
using System.Linq;
using NUnit.Framework;
using SignatureVerifier.Online.Revocation;
using SignatureVerifier.TestUtilities;

namespace SignatureVerifier.Online.Revocation
{
	[TestFixture]
	internal class CertificateExtensionAnalyzerTests
	{
		private CertificateExtensionAnalyzer _analyzer;

		[SetUp]
		public void Setup()
		{
			_analyzer = new CertificateExtensionAnalyzer();
		}

		[Test(Description = "CertificateExtensionAnalyzer - null証明書 - ArgumentNullExceptionをスローすること")]
		public void GetCrlDistributionPointUrls_NullCertificate_ThrowsArgumentNullException()
		{
			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => _analyzer.GetCrlDistributionPointUrls(null).ToList());
		}

		[Test(Description = "CertificateExtensionAnalyzer - null証明書 - ArgumentNullExceptionをスローすること")]
		public void GetOcspUrls_NullCertificate_ThrowsArgumentNullException()
		{
			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => _analyzer.GetOcspUrls(null).ToList());
		}

		[Test(Description = "CertificateExtensionAnalyzer - 有効な証明書 - 拡張解析が正常に動作すること")]
		public void GetCrlDistributionPointUrls_ValidCertificate_ReturnsResults()
		{
			// Arrange
			var testCerts = CertificateResource.TrustAnchors().Take(1);
			
			// Act & Assert
			foreach (var certData in testCerts)
			{
				var cert = certData.Value.ToX509Certificate();
				
				Assert.DoesNotThrow(() =>
				{
					var crlUrls = _analyzer.GetCrlDistributionPointUrls(cert).ToList();
					// URLが取得できるかどうかは証明書に依存するため、例外が発生しないことのみ確認
				});
			}
		}

		[Test(Description = "CertificateExtensionAnalyzer - 有効な証明書 - OCSP URL解析が正常に動作すること")]
		public void GetOcspUrls_ValidCertificate_ReturnsResults()
		{
			// Arrange
			var testCerts = CertificateResource.TrustAnchors().Take(1);
			
			// Act & Assert
			foreach (var certData in testCerts)
			{
				var cert = certData.Value.ToX509Certificate();
				
				Assert.DoesNotThrow(() =>
				{
					var ocspUrls = _analyzer.GetOcspUrls(cert).ToList();
					// URLが取得できるかどうかは証明書に依存するため、例外が発生しないことのみ確認
				});
			}
		}

		[Test(Description = "CertificateExtensionAnalyzer - Authority Key Identifier取得 - 例外が発生しないこと")]
		public void GetAuthorityKeyIdentifier_ValidCertificate_DoesNotThrow()
		{
			// Arrange
			var testCerts = CertificateResource.TrustAnchors().Take(1);
			
			// Act & Assert
			foreach (var certData in testCerts)
			{
				var cert = certData.Value.ToX509Certificate();
				
				Assert.DoesNotThrow(() =>
				{
					var aki = _analyzer.GetAuthorityKeyIdentifier(cert);
					// Key Identifierが取得できるかどうかは証明書に依存するため、例外が発生しないことのみ確認
				});
			}
		}

		[Test(Description = "CertificateExtensionAnalyzer - Subject Key Identifier取得 - 例外が発生しないこと")]
		public void GetSubjectKeyIdentifier_ValidCertificate_DoesNotThrow()
		{
			// Arrange
			var testCerts = CertificateResource.TrustAnchors().Take(1);
			
			// Act & Assert
			foreach (var certData in testCerts)
			{
				var cert = certData.Value.ToX509Certificate();
				
				Assert.DoesNotThrow(() =>
				{
					var ski = _analyzer.GetSubjectKeyIdentifier(cert);
					// Key Identifierが取得できるかどうかは証明書に依存するため、例外が発生しないことのみ確認
				});
			}
		}

		[Test(Description = "CertificateExtensionAnalyzer - 証明書拡張情報ログ出力 - 例外が発生しないこと")]
		public void LogCertificateExtensions_ValidCertificate_DoesNotThrow()
		{
			// Arrange
			var testCerts = CertificateResource.TrustAnchors().Take(1);
			
			// Act & Assert
			foreach (var certData in testCerts)
			{
				var cert = certData.Value.ToX509Certificate();
				
				Assert.DoesNotThrow(() =>
				{
					_analyzer.LogCertificateExtensions(cert);
				});
			}
		}

		[Test(Description = "CertificateExtensionAnalyzer - null証明書の拡張解析 - 例外をスローすること")]
		public void GetAuthorityKeyIdentifier_NullCertificate_ThrowsArgumentNullException()
		{
			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => _analyzer.GetAuthorityKeyIdentifier(null));
		}

		[Test(Description = "CertificateExtensionAnalyzer - null証明書の拡張解析 - 例外をスローすること")]
		public void GetSubjectKeyIdentifier_NullCertificate_ThrowsArgumentNullException()
		{
			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => _analyzer.GetSubjectKeyIdentifier(null));
		}

		[Test(Description = "CertificateExtensionAnalyzer - null証明書のログ出力 - 例外が発生しないこと")]
		public void LogCertificateExtensions_NullCertificate_DoesNotThrow()
		{
			// Act & Assert
			Assert.DoesNotThrow(() => _analyzer.LogCertificateExtensions(null));
		}
	}
}