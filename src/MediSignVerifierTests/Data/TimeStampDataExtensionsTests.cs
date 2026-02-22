using NUnit.Framework;

namespace SignatureVerifier.Data
{
	/// <summary>
	/// TimeStampDataExtensions の null 入力テスト
	/// </summary>
	public class TimeStampDataExtensionsTests
	{
		[Test(Description = "IsEqualsTimeStampHash: HashValue が null の場合 false を返す")]
		public void IsEqualsTimeStampHash_HashValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				HashValue = null,
				CalculatedValue = new byte[] { 0x01, 0x02 }
			};

			Assert.That(data.IsEqualsTimeStampHash(), Is.False);
		}

		[Test(Description = "IsEqualsTimeStampHash: CalculatedValue が null の場合 false を返す")]
		public void IsEqualsTimeStampHash_CalculatedValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				HashValue = new byte[] { 0x01, 0x02 },
				CalculatedValue = null
			};

			Assert.That(data.IsEqualsTimeStampHash(), Is.False);
		}

		[Test(Description = "IsEqualsTimeStampHash: 両方 null の場合 false を返す")]
		public void IsEqualsTimeStampHash_BothNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				HashValue = null,
				CalculatedValue = null
			};

			Assert.That(data.IsEqualsTimeStampHash(), Is.False);
		}

		[Test(Description = "IsEqualsTimeStampHash: 値が一致する場合 true を返す")]
		public void IsEqualsTimeStampHash_ValuesMatch_ReturnsTrue()
		{
			var data = new TimeStampData
			{
				HashValue = new byte[] { 0x01, 0x02, 0x03 },
				CalculatedValue = new byte[] { 0x01, 0x02, 0x03 }
			};

			Assert.That(data.IsEqualsTimeStampHash(), Is.True);
		}

		[Test(Description = "IsEqualsMessageDigest: MessageDigestValue が null の場合 false を返す")]
		public void IsEqualsMessageDigest_MessageDigestValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				MessageDigestValue = null,
				MessageCalculatedValue = new byte[] { 0x01, 0x02 }
			};

			Assert.That(data.IsEqualsMessageDigest(), Is.False);
		}

		[Test(Description = "IsEqualsMessageDigest: MessageCalculatedValue が null の場合 false を返す")]
		public void IsEqualsMessageDigest_MessageCalculatedValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				MessageDigestValue = new byte[] { 0x01, 0x02 },
				MessageCalculatedValue = null
			};

			Assert.That(data.IsEqualsMessageDigest(), Is.False);
		}

		[Test(Description = "IsEqualsMessageDigest: 両方 null の場合 false を返す")]
		public void IsEqualsMessageDigest_BothNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				MessageDigestValue = null,
				MessageCalculatedValue = null
			};

			Assert.That(data.IsEqualsMessageDigest(), Is.False);
		}

		[Test(Description = "IsEqualsCertificateHash: CertificateHashValue が null の場合 false を返す")]
		public void IsEqualsCertificateHash_CertificateHashValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				CertificateHashValue = null,
				CertificateCalculatedValue = new byte[] { 0x01, 0x02 }
			};

			Assert.That(data.IsEqualsCertificateHash(), Is.False);
		}

		[Test(Description = "IsEqualsCertificateHash: CertificateCalculatedValue が null の場合 false を返す")]
		public void IsEqualsCertificateHash_CertificateCalculatedValueNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				CertificateHashValue = new byte[] { 0x01, 0x02 },
				CertificateCalculatedValue = null
			};

			Assert.That(data.IsEqualsCertificateHash(), Is.False);
		}

		[Test(Description = "IsEqualsCertificateHash: 両方 null の場合 false を返す")]
		public void IsEqualsCertificateHash_BothNull_ReturnsFalse()
		{
			var data = new TimeStampData
			{
				CertificateHashValue = null,
				CertificateCalculatedValue = null
			};

			Assert.That(data.IsEqualsCertificateHash(), Is.False);
		}
	}
}
