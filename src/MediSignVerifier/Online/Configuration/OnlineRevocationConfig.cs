using System;

namespace SignatureVerifier.Online.Configuration
{
	/// <summary>
	/// オンライン失効確認の設定
	/// </summary>
	public class OnlineRevocationConfig
	{
		private TimeSpan _httpTimeout = TimeSpan.FromSeconds(30);
		private int _maxResponseSizeBytes = 1024 * 1024;
		private int _maxRetries = 2;
		private TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);

		/// <summary>
		/// オンライン失効確認を有効にするかどうかを示す値を取得または設定します。
		/// </summary>
		public bool Enabled { get; set; } = false;

		/// <summary>
		/// OCSPをCRLより優先するかどうかを示す値を取得または設定します。
		/// </summary>
		public bool PreferOcsp { get; set; } = true;

		/// <summary>
		/// HTTP通信のタイムアウト時間を取得または設定します。
		/// </summary>
		public TimeSpan HttpTimeout 
		{ 
			get => _httpTimeout;
			set
			{
				if (value <= TimeSpan.Zero)
					throw new ArgumentException("HttpTimeoutは正の値である必要があります", nameof(value));
				if (value > TimeSpan.FromMinutes(10))
					throw new ArgumentException("HttpTimeoutは10分以下である必要があります", nameof(value));
				_httpTimeout = value;
			}
		}

		/// <summary>
		/// 最大レスポンスサイズ（バイト）を取得または設定します。
		/// </summary>
		public int MaxResponseSizeBytes 
		{ 
			get => _maxResponseSizeBytes;
			set
			{
				if (value <= 0)
					throw new ArgumentException("MaxResponseSizeBytesは正の値である必要があります", nameof(value));
				if (value > 100 * 1024 * 1024) // 100MB制限
					throw new ArgumentException("MaxResponseSizeBytesは100MB以下である必要があります", nameof(value));
				_maxResponseSizeBytes = value;
			}
		}

		/// <summary>
		/// HTTP URLを許可するかどうかを示す値を取得または設定します。
		/// falseの場合、HTTPSのみを許可します。
		/// </summary>
		public bool AllowHttpUrls { get; set; } = false;

		/// <summary>
		/// 最大リトライ回数を取得または設定します。
		/// </summary>
		public int MaxRetries 
		{ 
			get => _maxRetries;
			set
			{
				if (value < 0)
					throw new ArgumentException("MaxRetriesは0以上である必要があります", nameof(value));
				if (value > 10)
					throw new ArgumentException("MaxRetriesは10以下である必要があります", nameof(value));
				_maxRetries = value;
			}
		}

		/// <summary>
		/// レスポンスキャッシュの有効期間を取得または設定します。
		/// </summary>
		public TimeSpan CacheDuration 
		{ 
			get => _cacheDuration;
			set
			{
				if (value < TimeSpan.Zero)
					throw new ArgumentException("CacheDurationは0以上である必要があります", nameof(value));
				if (value > TimeSpan.FromHours(24))
					throw new ArgumentException("CacheDurationは24時間以下である必要があります", nameof(value));
				_cacheDuration = value;
			}
		}

		/// <summary>
		/// オンライン取得に失敗した場合の動作を取得または設定します。
		/// </summary>
		public OnlineFailureBehavior OnFailure { get; set; } = OnlineFailureBehavior.TreatAsIndeterminate;
	}

	/// <summary>
	/// オンライン失効確認の失敗時の動作
	/// </summary>
	public enum OnlineFailureBehavior
	{
		/// <summary>
		/// 不確定として扱う
		/// </summary>
		TreatAsIndeterminate,

		/// <summary>
		/// 無効として扱う
		/// </summary>
		TreatAsInvalid,

		/// <summary>
		/// 例外をスローする
		/// </summary>
		ThrowException
	}
}