using System.Linq;

namespace SignatureVerifier.Data
{
	internal static class TimeStampDataExtensions
	{
		public static bool IsEqualsTimeStampHash(this TimeStampData data)
		{
			if (data.HashValue == null || data.CalculatedValue == null) return false;
			return data.HashValue.SequenceEqual(data.CalculatedValue);
		}

		public static bool IsEqualsMessageDigest(this TimeStampData data)
		{
			if (data.MessageDigestValue == null || data.MessageCalculatedValue == null) return false;
			return data.MessageDigestValue.SequenceEqual(data.MessageCalculatedValue);
		}

		public static bool IsEqualsCertificateHash(this TimeStampData data)
		{
			if (data.CertificateHashValue == null || data.CertificateCalculatedValue == null) return false;
			return data.CertificateHashValue.SequenceEqual(data.CertificateCalculatedValue);
		}
	}
}
