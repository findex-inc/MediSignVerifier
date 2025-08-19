using System;
using NUnit.Framework;

namespace SignatureVerifier.Data
{
	[TestFixture]
	internal class TimeStampConvertExceptionTests
	{
		[Test(Description = "TimeStampConvertException - 基本コンストラクター - プロパティが正しく設定されること")]
		public void Constructor_BasicParameters_SetsPropertiesCorrectly()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";

			// Act
			var exception = new TimeStampConvertException(itemName, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.Null);
			});
		}

		[Test(Description = "TimeStampConvertException - 内部例外付きコンストラクター - プロパティが正しく設定されること")]
		public void Constructor_WithInnerException_SetsPropertiesCorrectly()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";
			var innerException = new ArgumentException("Inner exception");

			// Act
			var exception = new TimeStampConvertException(itemName, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.SameAs(innerException));
			});
		}

		[Test(Description = "TimeStampConvertException - null引数 - 適切に処理されること")]
		public void Constructor_NullArguments_HandledAppropriately()
		{
			// Arrange & Act & Assert
			Assert.DoesNotThrow(() =>
			{
				var exception1 = new TimeStampConvertException(null, "message");
				Assert.That(exception1.ItemName, Is.Null);

				var exception2 = new TimeStampConvertException("item", null);
				Assert.That(exception2.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定

				var exception3 = new TimeStampConvertException(null, null, null);
				Assert.That(exception3.ItemName, Is.Null);
				Assert.That(exception3.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定
				Assert.That(exception3.InnerException, Is.Null);
			});
		}

		[Test(Description = "TimeStampConvertException - 空文字列引数 - 適切に処理されること")]
		public void Constructor_EmptyStringArguments_HandledAppropriately()
		{
			// Arrange
			var itemName = "";
			var message = "";

			// Act
			var exception = new TimeStampConvertException(itemName, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.ItemName, Is.EqualTo(string.Empty));
				Assert.That(exception.Message, Is.EqualTo(string.Empty));
			});
		}

		[Test(Description = "TimeStampConvertException - Exception基底クラスの機能 - 正常に継承されること")]
		public void Exception_BaseClassFunctionality_InheritsCorrectly()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";
			var innerException = new InvalidOperationException("Inner");

			// Act
			var exception = new TimeStampConvertException(itemName, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception, Is.InstanceOf<Exception>());
				Assert.That(exception.ToString(), Does.Contain(message));
				Assert.That(exception.ToString(), Does.Contain(innerException.GetType().Name));
			});
		}

		[Test(Description = "TimeStampConvertException - スロー・キャッチ - 正常に動作すること")]
		public void ThrowAndCatch_WorksCorrectly()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";

			// Act & Assert
			var caughtException = Assert.Throws<TimeStampConvertException>(() =>
			{
				throw new TimeStampConvertException(itemName, message);
			});

			Assert.Multiple(() =>
			{
				Assert.That(caughtException.ItemName, Is.EqualTo(itemName));
				Assert.That(caughtException.Message, Is.EqualTo(message));
			});
		}

		[Test(Description = "TimeStampConvertException - 複数インスタンス - それぞれ独立したプロパティを持つこと")]
		public void MultipleInstances_HaveIndependentProperties()
		{
			// Arrange & Act
			var exception1 = new TimeStampConvertException("Item1", "Message1");
			var exception2 = new TimeStampConvertException("Item2", "Message2");

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception1.ItemName, Is.EqualTo("Item1"));
				Assert.That(exception1.Message, Is.EqualTo("Message1"));
				Assert.That(exception2.ItemName, Is.EqualTo("Item2"));
				Assert.That(exception2.Message, Is.EqualTo("Message2"));
				Assert.That(exception1.ItemName, Is.Not.EqualTo(exception2.ItemName));
				Assert.That(exception1.Message, Is.Not.EqualTo(exception2.Message));
			});
		}

		[Test(Description = "TimeStampConvertException - 長い文字列 - 正常に処理されること")]
		public void Constructor_LongStrings_HandledCorrectly()
		{
			// Arrange
			var longItemName = new string('A', 1000);
			var longMessage = new string('B', 2000);

			// Act
			var exception = new TimeStampConvertException(longItemName, longMessage);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.ItemName, Is.EqualTo(longItemName));
				Assert.That(exception.Message, Is.EqualTo(longMessage));
				Assert.That(exception.ItemName.Length, Is.EqualTo(1000));
				Assert.That(exception.Message.Length, Is.EqualTo(2000));
			});
		}
	}
}