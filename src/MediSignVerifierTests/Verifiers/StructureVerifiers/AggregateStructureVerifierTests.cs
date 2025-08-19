using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;

namespace SignatureVerifier.Verifiers.StructureVerifiers
{
	[TestFixture]
	internal class AggregateStructureVerifierTests
	{
		private VerificationConfig _config;
		private Mock<ISignedDocument> _mockDocument;

		[SetUp]
		public void Setup()
		{
			_config = new VerificationConfig();
			_mockDocument = new Mock<ISignedDocument>();
		}

		[Test(Description = "統合構造検証 - 全ての検証器が正常な場合にVALIDを返すこと")]
		public void Verify_AllValidVerifiers_ReturnsValid()
		{
			// Arrange
			var mockVerifiers = new List<Mock<IStructureVerifier>>();
			for (int i = 0; i < 3; i++)
			{
				var mockVerifier = new Mock<IStructureVerifier>();
				var result = new VerificationResult(VerificationStatus.VALID, new[]
				{
					new VerificationResultItem(VerificationStatus.VALID, SignatureSourceType.None, "TestSource", $"Test{i}", "TestMapped", "正常")
				});
				mockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(result);
				mockVerifiers.Add(mockVerifier);
			}

			var target = new AggregateStructureVerifier(_config, mockVerifiers.Select(x => x.Object));

			// Act
			var actual = target.Verify(_mockDocument.Object);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(actual.Status, Is.EqualTo(VerificationStatus.VALID));
				Assert.That(actual.Items.Count(), Is.EqualTo(3));
				Assert.That(actual.Items.All(x => x.Status == VerificationStatus.VALID), Is.True);
			});

			// 全ての検証器が呼び出されたことを確認
			foreach (var mockVerifier in mockVerifiers)
			{
				mockVerifier.Verify(x => x.Verify(_mockDocument.Object), Times.Once);
			}
		}

		[Test(Description = "統合構造検証 - 一つの検証器が無効な場合にINVALIDを返すこと")]
		public void Verify_OneInvalidVerifier_ReturnsInvalid()
		{
			// Arrange
			var mockVerifiers = new List<Mock<IStructureVerifier>>();
			
			// 正常な検証器
			var validMockVerifier = new Mock<IStructureVerifier>();
			var validResult = new VerificationResult(VerificationStatus.VALID, new[]
			{
				new VerificationResultItem(VerificationStatus.VALID, SignatureSourceType.None, "TestSource", "Valid", "TestMapped", "正常")
			});
			validMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(validResult);
			mockVerifiers.Add(validMockVerifier);

			// 無効な検証器
			var invalidMockVerifier = new Mock<IStructureVerifier>();
			var invalidResult = new VerificationResult(VerificationStatus.INVALID, new[]
			{
				new VerificationResultItem(VerificationStatus.INVALID, SignatureSourceType.None, "TestSource", "Invalid", "TestMapped", "エラー")
			});
			invalidMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(invalidResult);
			mockVerifiers.Add(invalidMockVerifier);

			// 実行されない検証器
			var notExecutedMockVerifier = new Mock<IStructureVerifier>();
			mockVerifiers.Add(notExecutedMockVerifier);

			var target = new AggregateStructureVerifier(_config, mockVerifiers.Select(x => x.Object));

			// Act
			var actual = target.Verify(_mockDocument.Object);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(actual.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(actual.Items.Count(), Is.EqualTo(2)); // 最初の2つのみ実行
			});

			// 最初の2つが呼び出され、3つ目は呼び出されないことを確認
			validMockVerifier.Verify(x => x.Verify(_mockDocument.Object), Times.Once);
			invalidMockVerifier.Verify(x => x.Verify(_mockDocument.Object), Times.Once);
			notExecutedMockVerifier.Verify(x => x.Verify(_mockDocument.Object), Times.Never);
		}

		[Test(Description = "統合構造検証 - 継続フラグありの場合に全ての検証器を実行すること")]
		public void Verify_ContinueIfInvalidTrue_ExecutesAllVerifiers()
		{
			// Arrange
			var mockVerifiers = new List<Mock<IStructureVerifier>>();
			
			// 無効な検証器
			var invalidMockVerifier = new Mock<IStructureVerifier>();
			var invalidResult = new VerificationResult(VerificationStatus.INVALID, new[]
			{
				new VerificationResultItem(VerificationStatus.INVALID, SignatureSourceType.None, "TestSource", "Invalid", "TestMapped", "エラー")
			});
			invalidMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(invalidResult);
			mockVerifiers.Add(invalidMockVerifier);

			// 正常な検証器
			var validMockVerifier = new Mock<IStructureVerifier>();
			var validResult = new VerificationResult(VerificationStatus.VALID, new[]
			{
				new VerificationResultItem(VerificationStatus.VALID, SignatureSourceType.None, "TestSource", "Valid", "TestMapped", "正常")
			});
			validMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(validResult);
			mockVerifiers.Add(validMockVerifier);

			var target = new AggregateStructureVerifier(_config, mockVerifiers.Select(x => x.Object), true);

			// Act
			var actual = target.Verify(_mockDocument.Object);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(actual.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(actual.Items.Count(), Is.EqualTo(2)); // 全て実行される
			});

			// 全ての検証器が呼び出されることを確認
			foreach (var mockVerifier in mockVerifiers)
			{
				mockVerifier.Verify(x => x.Verify(_mockDocument.Object), Times.Once);
			}
		}

		[Test(Description = "統合構造検証 - 空の検証器リストでVALIDを返すこと")]
		public void Verify_EmptyVerifiers_ReturnsValid()
		{
			// Arrange
			var emptyVerifiers = new List<IStructureVerifier>();
			var target = new AggregateStructureVerifier(_config, emptyVerifiers);

			// Act
			var actual = target.Verify(_mockDocument.Object);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(actual.Status, Is.EqualTo(VerificationStatus.VALID));
				Assert.That(actual.Items.Count(), Is.EqualTo(0));
			});
		}

		[Test(Description = "統合構造検証 - 検証器のイベントが正しく中継されること")]
		public void Verify_VerifierEvents_AreProperlyRelayed()
		{
			// Arrange
			var mockVerifier = new Mock<IStructureVerifier>();
			var result = new VerificationResult(VerificationStatus.INVALID, new[]
			{
				new VerificationResultItem(VerificationStatus.INVALID, SignatureSourceType.None, "TestSource", "Test", "TestMapped", "エラー")
			});
			
			mockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(result);

			var target = new AggregateStructureVerifier(_config, new[] { mockVerifier.Object });

			VerifiedEventArgs receivedEvent = null;
			target.VerifiedEvent += (sender, args) => receivedEvent = args;

			// イベントを発生させる
			var testEventArgs = new VerifiedEventArgs(VerificationStatus.INVALID, "Test", "エラーメッセージ");
			mockVerifier.Raise(x => x.VerifiedEvent += null, testEventArgs);

			// Act
			target.Verify(_mockDocument.Object);

			// Assert
			Assert.That(receivedEvent, Is.Not.Null);
			Assert.Multiple(() =>
			{
				Assert.That(receivedEvent.Status, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(receivedEvent.Source, Is.EqualTo("Test"));
				Assert.That(receivedEvent.Message, Is.EqualTo("エラーメッセージ"));
			});
		}

		[Test(Description = "統合構造検証 - VALID状態のイベントは中継されないこと")]
		public void Verify_ValidEvents_AreNotRelayed()
		{
			// Arrange
			var mockVerifier = new Mock<IStructureVerifier>();
			var result = new VerificationResult(VerificationStatus.VALID, new[]
			{
				new VerificationResultItem(VerificationStatus.VALID, SignatureSourceType.None, "TestSource", "Test", "TestMapped", "正常")
			});
			
			mockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(result);

			var target = new AggregateStructureVerifier(_config, new[] { mockVerifier.Object });

			var eventFired = false;
			target.VerifiedEvent += (sender, args) => eventFired = true;

			// VALID状態のイベントを発生させる
			var validEventArgs = new VerifiedEventArgs(VerificationStatus.VALID, "Test", "正常メッセージ");
			mockVerifier.Raise(x => x.VerifiedEvent += null, validEventArgs);

			// Act
			target.Verify(_mockDocument.Object);

			// Assert
			Assert.That(eventFired, Is.False, "VALID状態のイベントは中継されないはず");
		}

		[Test(Description = "統合構造検証 - INDETERMINATE状態を適切に処理すること")]
		public void Verify_IndeterminateStatus_IsHandledCorrectly()
		{
			// Arrange
			var mockVerifiers = new List<Mock<IStructureVerifier>>();
			
			// VALID検証器
			var validMockVerifier = new Mock<IStructureVerifier>();
			var validResult = new VerificationResult(VerificationStatus.VALID, new[]
			{
				new VerificationResultItem(VerificationStatus.VALID, SignatureSourceType.None, "TestSource", "Valid", "TestMapped", "正常")
			});
			validMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(validResult);
			mockVerifiers.Add(validMockVerifier);

			// INDETERMINATE検証器
			var indeterminateMockVerifier = new Mock<IStructureVerifier>();
			var indeterminateResult = new VerificationResult(VerificationStatus.INDETERMINATE, new[]
			{
				new VerificationResultItem(VerificationStatus.INDETERMINATE, SignatureSourceType.None, "TestSource", "Indeterminate", "TestMapped", "未確定")
			});
			indeterminateMockVerifier.Setup(x => x.Verify(It.IsAny<ISignedDocument>())).Returns(indeterminateResult);
			mockVerifiers.Add(indeterminateMockVerifier);

			var target = new AggregateStructureVerifier(_config, mockVerifiers.Select(x => x.Object), true);

			// Act
			var actual = target.Verify(_mockDocument.Object);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(actual.Status, Is.EqualTo(VerificationStatus.INDETERMINATE));
				Assert.That(actual.Items.Count(), Is.EqualTo(2));
			});
		}
	}
}