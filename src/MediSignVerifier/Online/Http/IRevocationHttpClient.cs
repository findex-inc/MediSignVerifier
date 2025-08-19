using System;
using System.Threading;
using System.Threading.Tasks;

namespace SignatureVerifier.Online.Http
{
	/// <summary>
	/// 失効情報のHTTP通信を行うインターフェース
	/// </summary>
	internal interface IRevocationHttpClient : IDisposable
	{
		/// <summary>
		/// 指定されたURLからCRLをダウンロードします。
		/// </summary>
		/// <param name="url">CRLのURL</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>CRLのバイナリデータ</returns>
		Task<byte[]> DownloadCrlAsync(string url, CancellationToken cancellationToken = default);

		/// <summary>
		/// 指定されたURLにOCSP要求を送信し、レスポンスを取得します。
		/// </summary>
		/// <param name="url">OCSP ResponderのURL</param>
		/// <param name="request">OCSP要求データ</param>
		/// <param name="cancellationToken">キャンセルトークン</param>
		/// <returns>OCSPレスポンスのバイナリデータ</returns>
		Task<byte[]> QueryOcspAsync(string url, byte[] request, CancellationToken cancellationToken = default);
	}
}