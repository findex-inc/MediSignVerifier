using System;
using System.Linq;
using NUnit.Framework;

namespace SignatureVerifier.Verifiers
{
	[TestFixture]
	internal class TimeStampValidationExceptionTests
	{
		[Test(Description = "TimeStampValidationException - 基本コンストラクター - デフォルトでINVALIDステータスが設定されること")]
		public void Constructor_BasicParameters_SetsDefaultInvalidStatus()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";

			// Act
			var exception = new TimeStampValidationException(itemName, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.Null);
			});
		}

		[Test(Description = "TimeStampValidationException - 内部例外付きコンストラクター - プロパティが正しく設定されること")]
		public void Constructor_WithInnerException_SetsPropertiesCorrectly()
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test error message";
			var innerException = new ArgumentException("Inner exception");

			// Act
			var exception = new TimeStampValidationException(itemName, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.SameAs(innerException));
			});
		}

		[Test(Description = "TimeStampValidationException - ステータス指定コンストラクター - カスタムステータスが設定されること")]
		public void Constructor_WithCustomStatus_SetsCustomStatus()
		{
			// Arrange
			var status = VerificationStatus.INDETERMINATE;
			var itemName = "TestItem";
			var message = "Test error message";

			// Act
			var exception = new TimeStampValidationException(status, itemName, message);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(VerificationStatus.INDETERMINATE));
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.Null);
			});
		}

		[Test(Description = "TimeStampValidationException - 全パラメータ指定コンストラクター - 全てのプロパティが正しく設定されること")]
		public void Constructor_AllParameters_SetsAllPropertiesCorrectly()
		{
			// Arrange
			var status = VerificationStatus.VALID;
			var itemName = "TestItem";
			var message = "Test error message";
			var innerException = new InvalidOperationException("Inner");

			// Act
			var exception = new TimeStampValidationException(status, itemName, message, innerException);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exception.Status, Is.EqualTo(VerificationStatus.VALID));
				Assert.That(exception.ItemName, Is.EqualTo(itemName));
				Assert.That(exception.Message, Is.EqualTo(message));
				Assert.That(exception.InnerException, Is.SameAs(innerException));
			});
		}

		[Test(Description = "TimeStampValidationException - 各VerificationStatusの値 - 正しく設定されること")]
		[TestCase(VerificationStatus.VALID)]
		[TestCase(VerificationStatus.INVALID)]
		[TestCase(VerificationStatus.INDETERMINATE)]
		public void Constructor_DifferentStatuses_SetCorrectly(VerificationStatus status)
		{
			// Arrange
			var itemName = "TestItem";
			var message = "Test message";

			// Act
			var exception = new TimeStampValidationException(status, itemName, message);

			// Assert
			Assert.That(exception.Status, Is.EqualTo(status));
		}

		[Test(Description = "TimeStampValidationException - null引数 - 適切に処理されること")]
		public void Constructor_NullArguments_HandledAppropriately()
		{
			// Arrange & Act & Assert
			Assert.DoesNotThrow(() =>
			{
				var exception1 = new TimeStampValidationException(null, "message");
				Assert.That(exception1.ItemName, Is.Null);

				var exception2 = new TimeStampValidationException("item", null);
				Assert.That(exception2.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定

				var exception3 = new TimeStampValidationException(VerificationStatus.VALID, null, null, null);
				Assert.That(exception3.ItemName, Is.Null);
				Assert.That(exception3.Message, Is.Not.Null); // .NETは例外にデフォルトメッセージを設定
				Assert.That(exception3.InnerException, Is.Null);
			});
		}

		[Test(Description = "TimeStampValidationException - スロー・キャッチ - 正常に動作すること")]
		public void ThrowAndCatch_WorksCorrectly()
		{
			// Arrange
			var status = VerificationStatus.INVALID;
			var itemName = "TestItem";
			var message = "Test error message";

			// Act & Assert
			var caughtException = Assert.Throws<TimeStampValidationException>(() =>
			{
				throw new TimeStampValidationException(status, itemName, message);
			});

			Assert.Multiple(() =>
			{
				Assert.That(caughtException.Status, Is.EqualTo(status));
				Assert.That(caughtException.ItemName, Is.EqualTo(itemName));
				Assert.That(caughtException.Message, Is.EqualTo(message));
			});
		}
	}

	[TestFixture]
	internal class TimeStampValidationExceptionsTests
	{
		[Test(Description = "TimeStampValidationExceptions - コンストラクター - 空のリストとして初期化されること")]
		public void Constructor_InitializesAsEmptyList()
		{
			// Act
			var exceptions = new TimeStampValidationExceptions();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exceptions, Is.Not.Null);
				Assert.That(exceptions.Count, Is.EqualTo(0));
				Assert.That(exceptions, Is.InstanceOf<System.Collections.Generic.List<TimeStampValidationException>>());
			});
		}

		[Test(Description = "TimeStampValidationExceptions - Add操作 - 例外を正常に追加できること")]
		public void Add_AddsExceptionsCorrectly()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			var exception1 = new TimeStampValidationException("Item1", "Message1");
			var exception2 = new TimeStampValidationException(VerificationStatus.INDETERMINATE, "Item2", "Message2");

			// Act
			exceptions.Add(exception1);
			exceptions.Add(exception2);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exceptions.Count, Is.EqualTo(2));
				Assert.That(exceptions[0], Is.SameAs(exception1));
				Assert.That(exceptions[1], Is.SameAs(exception2));
			});
		}

		[Test(Description = "TimeStampValidationExceptions - List機能 - 基底クラスの機能を正常に継承すること")]
		public void ListFunctionality_InheritsCorrectly()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			var exception1 = new TimeStampValidationException("Item1", "Message1");
			var exception2 = new TimeStampValidationException("Item2", "Message2");
			var exception3 = new TimeStampValidationException("Item3", "Message3");

			// Act
			exceptions.Add(exception1);
			exceptions.Add(exception2);
			exceptions.Insert(1, exception3);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(exceptions.Count, Is.EqualTo(3));
				Assert.That(exceptions[0], Is.SameAs(exception1));
				Assert.That(exceptions[1], Is.SameAs(exception3)); // Inserted at index 1
				Assert.That(exceptions[2], Is.SameAs(exception2));
			});
		}

		[Test(Description = "TimeStampValidationExceptions - Remove操作 - 例外を正常に削除できること")]
		public void Remove_RemovesExceptionsCorrectly()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			var exception1 = new TimeStampValidationException("Item1", "Message1");
			var exception2 = new TimeStampValidationException("Item2", "Message2");
			
			exceptions.Add(exception1);
			exceptions.Add(exception2);

			// Act
			var removed = exceptions.Remove(exception1);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(removed, Is.True);
				Assert.That(exceptions.Count, Is.EqualTo(1));
				Assert.That(exceptions[0], Is.SameAs(exception2));
			});
		}

		[Test(Description = "TimeStampValidationExceptions - Clear操作 - 全ての例外を削除できること")]
		public void Clear_RemovesAllExceptions()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			exceptions.Add(new TimeStampValidationException("Item1", "Message1"));
			exceptions.Add(new TimeStampValidationException("Item2", "Message2"));

			// Act
			exceptions.Clear();

			// Assert
			Assert.That(exceptions.Count, Is.EqualTo(0));
		}

		[Test(Description = "TimeStampValidationExceptions - LINQ操作 - 正常に動作すること")]
		public void LinqOperations_WorkCorrectly()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			exceptions.Add(new TimeStampValidationException(VerificationStatus.INVALID, "Item1", "Message1"));
			exceptions.Add(new TimeStampValidationException(VerificationStatus.VALID, "Item2", "Message2"));
			exceptions.Add(new TimeStampValidationException(VerificationStatus.INVALID, "Item3", "Message3"));

			// Act
			var invalidExceptions = exceptions.Where(e => e.Status == VerificationStatus.INVALID).ToList();
			var validExceptions = exceptions.Where(e => e.Status == VerificationStatus.VALID).ToList();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(invalidExceptions.Count, Is.EqualTo(2));
				Assert.That(validExceptions.Count, Is.EqualTo(1));
				Assert.That(invalidExceptions.All(e => e.Status == VerificationStatus.INVALID), Is.True);
				Assert.That(validExceptions.All(e => e.Status == VerificationStatus.VALID), Is.True);
			});
		}

		[Test(Description = "TimeStampValidationExceptions - foreach操作 - 正常に動作すること")]
		public void ForEachOperation_WorksCorrectly()
		{
			// Arrange
			var exceptions = new TimeStampValidationExceptions();
			var exception1 = new TimeStampValidationException("Item1", "Message1");
			var exception2 = new TimeStampValidationException("Item2", "Message2");
			
			exceptions.Add(exception1);
			exceptions.Add(exception2);

			// Act
			var itemNames = new System.Collections.Generic.List<string>();
			foreach (var exception in exceptions)
			{
				itemNames.Add(exception.ItemName);
			}

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(itemNames.Count, Is.EqualTo(2));
				Assert.That(itemNames[0], Is.EqualTo("Item1"));
				Assert.That(itemNames[1], Is.EqualTo("Item2"));
			});
		}
	}
}