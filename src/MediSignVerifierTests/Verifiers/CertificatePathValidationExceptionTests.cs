using System;
using NUnit.Framework;

namespace SignatureVerifier.Verifiers
{
	[TestFixture]
	internal class CertificatePathValidationExceptionTests
	{
		[Test(Description = "CertificatePathValidationException - 基本コンストラクター - プロパティが正しく設定されること")]
		public void Constructor_BasicParameters_SetsPropertiesCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var message = "Test error message";

			// Act
			var exception = new CertificatePathValidationException(status, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.Null);
			});
		}

		[Test(Description = "CertificatePathValidationException - 内部例外付きコンストラクター - プロパティが正しく設定されること")]
		public void Constructor_WithInnerException_SetsPropertiesCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INDETERMINATE;
			var message = "Test error message";
			var innerException = new ArgumentException("Inner exception");

			// Act
			var exception = new CertificatePathValidationException(status, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.SameAs(innerException));
			});
		}

		[Test(Description = "CertificatePathValidationException - 各VerificationStatusの値 - 正しく設定されること")]
		[TestCase(VerificationStatus.VALID)]
		[TestCase(VerificationStatus.INVALID)]
		[TestCase(VerificationStatus.INDETERMINATE)]
		public void Constructor_DifferentStatuses_SetCorrectly(VerificationStatus status)
		{
			// Arrange
			var message = "Test message";

			// Act
			var exception = new CertificatePathValidationException(status, message);

			// Assert
			Assert.That(exception.Status, Is.EqualTo(status));
		}

		[Test(Description = "CertificatePathValidationException - null引数 - 適切に処理されること")]
		public void Constructor_NullArguments_HandledAppropriately()
		{
			// Arrange & Act & Assert
			Assert.DoesNotThrow(() =>
			{
				var exception1 = new CertificatePathValidationException(VerificationStatus.INVALID, null);
				Assert.That(exception1.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定

				var exception2 = new CertificatePathValidationException(VerificationStatus.VALID, null, null);
				Assert.That(exception2.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定
				Assert.That(exception2.InnerException, Is.Null);
			});
		}

		[Test(Description = "CertificatePathValidationException - 空文字列メッセージ - 適切に処理されること")]
		public void Constructor_EmptyMessage_HandledAppropriately()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var message = "";

			// Act
			var exception = new CertificatePathValidationException(status, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(string.Empty));
			});
		}

		[Test(Description = "CertificatePathValidationException - Exception基底クラスの機能 - 正常に継承されること")]
		public void Exception_BaseClassFunctionality_InheritsCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var message = "Test error message";
			var innerException = new InvalidOperationException("Inner");

			// Act
			var exception = new CertificatePathValidationException(status, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception, Is.InstanceOf<Exception>());
				Assert.That(exception.ToString(), Does.Contain(message));
				Assert.That(exception.ToString(), Does.Contain(innerException.GetType().Name));
			});
		}

		[Test(Description = "CertificatePathValidationException - スロー・キャッチ - 正常に動作すること")]
		public void ThrowAndCatch_WorksCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INDETERMINATE;
			var message = "Test error message";

			// Act & Assert
			var caughtException = Assert.Throws<CertificatePathValidationException>(() =>
			{
				throw new CertificatePathValidationException(status, message);
			});

			Assert.Multiple(() =>
			{
				Assert.That(caughtException.Status, Is.EqualTo(status));
				Assert.That(caughtException.Message, Is.EqualTo(message));
			});
		}

		[Test(Description = "CertificatePathValidationException - 複数インスタンス - それぞれ独立したプロパティを持つこと")]
		public void MultipleInstances_HaveIndependentProperties()
		{
			// Arrange & Act
			var exception1 = new CertificatePathValidationException(VerificationStatus.INVALID, "Message1");
			var exception2 = new CertificatePathValidationException(VerificationStatus.VALID, "Message2");

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception1.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(exception1.Message, Is.EqualTo("Message1"));
				Assert.That(exception2.Status, Is.EqualTo(VerificationStatus.VALID));
				Assert.That(exception2.Message, Is.EqualTo("Message2"));
				Assert.That(exception1.Status, Is.Not.EqualTo(exception2.Status));
				Assert.That(exception1.Message, Is.Not.EqualTo(exception2.Message));
			});
		}

		[Test(Description = "CertificatePathValidationException - 長いメッセージ - 正常に処理されること")]
		public void Constructor_LongMessage_HandledCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var longMessage = new string('X', 2000);

			// Act
			var exception = new CertificatePathValidationException(status, longMessage);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(longMessage));
				Assert.That(exception.Message.Length, Is.EqualTo(2000));
			});
		}

		[Test(Description = "CertificatePathValidationException - ネストした内部例外 - 正常に処理されること")]
		public void Constructor_NestedInnerExceptions_HandledCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var message = "Outer message";
			var innerInnerException = new ArgumentException("Inner inner exception");
			var innerException = new InvalidOperationException("Inner exception", innerInnerException);

			// Act
			var exception = new CertificatePathValidationException(status, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.SameAs(innerException));
				Assert.That(exception.InnerException.InnerException, Is.SameAs(innerInnerException));
			});
		}

		[Test(Description = "CertificatePathValidationException - 特殊文字を含むメッセージ - 正常に処理されること")]
		public void Constructor_SpecialCharactersInMessage_HandledCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var specialMessage = "特殊文字テスト: 日本語、émojis 🔐, newlines\n\r, tabs\t, quotes\"'";

			// Act
			var exception = new CertificatePathValidationException(status, specialMessage);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(status));
				Assert.That(exception.Message, Is.EqualTo(specialMessage));
			});
		}
	}
}