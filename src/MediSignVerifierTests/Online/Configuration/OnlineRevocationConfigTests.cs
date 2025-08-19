using System;
using NUnit.Framework;
using SignatureVerifier.Online.Configuration;

namespace SignatureVerifier.Online.Configuration
{
	[TestFixture]
	internal class OnlineRevocationConfigTests
	{
		[Test(Description = "OnlineRevocationConfig - デフォルト設定 - 期待される初期値が設定されること")]
		public void Constructor_DefaultValues_SetsExpectedDefaults()
		{
			// Arrange & Act
			var config = new OnlineRevocationConfig();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(config.Enabled, Is.False, "デフォルトで無効であること");
				Assert.That(config.PreferOcsp, Is.True, "デフォルトでOCSP優先であること");
				Assert.That(config.HttpTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)), "デフォルトタイムアウトが30秒であること");
				Assert.That(config.MaxResponseSizeBytes, Is.EqualTo(1024 * 1024), "デフォルト最大レスポンスサイズが1MBであること");
				Assert.That(config.AllowHttpUrls, Is.False, "デフォルトでHTTP URLが無効であること");
				Assert.That(config.MaxRetries, Is.EqualTo(2), "デフォルト最大リトライ回数が2回であること");
				Assert.That(config.CacheDuration, Is.EqualTo(TimeSpan.FromMinutes(5)), "デフォルトキャッシュ時間が5分であること");
				Assert.That(config.OnFailure, Is.EqualTo(OnlineFailureBehavior.TreatAsIndeterminate), "デフォルト失敗時動作が不確定扱いであること");
			});
		}

		[Test(Description = "OnlineRevocationConfig - プロパティ設定 - 設定した値が正しく反映されること")]
		public void Properties_SetValues_ReflectsCorrectly()
		{
			// Arrange
			var config = new OnlineRevocationConfig();

			// Act
			config.Enabled = true;
			config.PreferOcsp = false;
			config.HttpTimeout = TimeSpan.FromSeconds(60);
			config.MaxResponseSizeBytes = 2048 * 1024;
			config.AllowHttpUrls = true;
			config.MaxRetries = 5;
			config.CacheDuration = TimeSpan.FromMinutes(10);
			config.OnFailure = OnlineFailureBehavior.ThrowException;

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(config.Enabled, Is.True);
				Assert.That(config.PreferOcsp, Is.False);
				Assert.That(config.HttpTimeout, Is.EqualTo(TimeSpan.FromSeconds(60)));
				Assert.That(config.MaxResponseSizeBytes, Is.EqualTo(2048 * 1024));
				Assert.That(config.AllowHttpUrls, Is.True);
				Assert.That(config.MaxRetries, Is.EqualTo(5));
				Assert.That(config.CacheDuration, Is.EqualTo(TimeSpan.FromMinutes(10)));
				Assert.That(config.OnFailure, Is.EqualTo(OnlineFailureBehavior.ThrowException));
			});
		}

		[TestCase(OnlineFailureBehavior.TreatAsIndeterminate)]
		[TestCase(OnlineFailureBehavior.TreatAsInvalid)]
		[TestCase(OnlineFailureBehavior.ThrowException)]
		[Test(Description = "OnlineFailureBehavior - 各値 - 正しく設定されること")]
		public void OnFailureBehavior_AllValues_SetCorrectly(OnlineFailureBehavior behavior)
		{
			// Arrange
			var config = new OnlineRevocationConfig();

			// Act
			config.OnFailure = behavior;

			// Assert
			Assert.That(config.OnFailure, Is.EqualTo(behavior));
		}

		[Test(Description = "OnlineRevocationConfig - 極端な値の設定 - 適切に処理されること")]
		public void Properties_ExtremeValues_HandledAppropriately()
		{
			// Arrange
			var config = new OnlineRevocationConfig();

			// Act & Assert
			Assert.DoesNotThrow(() =>
			{
				config.HttpTimeout = TimeSpan.Zero;
				config.HttpTimeout = TimeSpan.MaxValue;
				config.MaxResponseSizeBytes = 0;
				config.MaxResponseSizeBytes = int.MaxValue;
				config.MaxRetries = 0;
				config.MaxRetries = int.MaxValue;
				config.CacheDuration = TimeSpan.Zero;
				config.CacheDuration = TimeSpan.MaxValue;
			});
		}
	}
}