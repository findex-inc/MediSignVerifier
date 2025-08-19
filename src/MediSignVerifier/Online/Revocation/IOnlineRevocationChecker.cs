using System.Threading;
using System.Threading.Tasks;
using Org.BouncyCastle.X509;
using SignatureVerifier.Data;
using SignatureVerifier.Online.Configuration;

namespace SignatureVerifier.Online.Revocation
{
	/// <summary>
	/// オンライン失効確認チェッカーのインターフェース
	/// </summary>
	internal interface IOnlineRevocationChecker
	{
		/// <summary>
		/// オンライン失効確認データで既存の検証データを強化します。
		/// </summary>
		/// <param name="originalData">元の検証データ</param>
		/// <param name="certificate">対象証明書</param>
		/// <param name="issuer">発行者証明書</param>
		/// <param name="config">設定</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>強化された検証データ</returns>
		Task<CertificatePathValidationData> EnrichWithOnlineDataAsync(
			CertificatePathValidationData originalData,
			X509Certificate certificate,
			X509Certificate issuer,
			OnlineRevocationConfig config,
			CancellationToken cancellationToken = default);

		/// <summary>
		/// キャッシュをクリアします。
		/// </summary>
		void ClearCache();

		/// <summary>
		/// 期限切れキャッシュを削除します。
		/// </summary>
		void CleanupExpiredCache();
	}
}