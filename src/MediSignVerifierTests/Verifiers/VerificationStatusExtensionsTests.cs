using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SignatureVerifier.Verifiers
{
	[TestFixture]
	internal class VerificationStatusExtensionsTests
	{
		[Test(Description = "ToConclusion - 全てVALID - VALIDを返すこと")]
		public void ToConclusion_AllValid_ReturnsValid()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.VALID,
				VerificationStatus.VALID,
				VerificationStatus.VALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.VALID));
		}

		[Test(Description = "ToConclusion - INVALIDが含まれる - INVALIDを返すこと")]
		public void ToConclusion_ContainsInvalid_ReturnsInvalid()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.VALID,
				VerificationStatus.INVALID,
				VerificationStatus.VALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - INDETERMINATEが含まれる（INVALIDなし） - INDETERMINATEを返すこと")]
		public void ToConclusion_ContainsIndeterminateWithoutInvalid_ReturnsIndeterminate()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.VALID,
				VerificationStatus.INDETERMINATE,
				VerificationStatus.VALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INDETERMINATE));
		}

		[Test(Description = "ToConclusion - INVALIDとINDETERMINATEが両方含まれる - INVALIDを返すこと（優先順位）")]
		public void ToConclusion_ContainsBothInvalidAndIndeterminate_ReturnsInvalid()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.VALID,
				VerificationStatus.INVALID,
				VerificationStatus.INDETERMINATE,
				VerificationStatus.VALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - 空のコレクション（デフォルト指定なし） - デフォルトVALIDを返すこと")]
		public void ToConclusion_EmptyCollection_ReturnsDefaultValid()
		{
			// Arrange
			var statuses = new VerificationStatus[0];

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.VALID));
		}

		[Test(Description = "ToConclusion - 空のコレクション（カスタムデフォルト） - カスタムデフォルトを返すこと")]
		public void ToConclusion_EmptyCollectionWithCustomDefault_ReturnsCustomDefault()
		{
			// Arrange
			var statuses = new VerificationStatus[0];
			var customDefault = VerificationStatus.INDETERMINATE;

			// Act
			var result = statuses.ToConclusion(customDefault);

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INDETERMINATE));
		}

		[Test(Description = "ToConclusion - 単一VALID - VALIDを返すこと")]
		public void ToConclusion_SingleValid_ReturnsValid()
		{
			// Arrange
			var statuses = new[] { VerificationStatus.VALID };

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.VALID));
		}

		[Test(Description = "ToConclusion - 単一INVALID - INVALIDを返すこと")]
		public void ToConclusion_SingleInvalid_ReturnsInvalid()
		{
			// Arrange
			var statuses = new[] { VerificationStatus.INVALID };

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - 単一INDETERMINATE - INDETERMINATEを返すこと")]
		public void ToConclusion_SingleIndeterminate_ReturnsIndeterminate()
		{
			// Arrange
			var statuses = new[] { VerificationStatus.INDETERMINATE };

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INDETERMINATE));
		}

		[Test(Description = "ToConclusion - 複数INVALID - INVALIDを返すこと")]
		public void ToConclusion_MultipleInvalid_ReturnsInvalid()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.INVALID,
				VerificationStatus.INVALID,
				VerificationStatus.INVALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - 複数INDETERMINATE - INDETERMINATEを返すこと")]
		public void ToConclusion_MultipleIndeterminate_ReturnsIndeterminate()
		{
			// Arrange
			var statuses = new[]
			{
				VerificationStatus.INDETERMINATE,
				VerificationStatus.INDETERMINATE,
				VerificationStatus.INDETERMINATE
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INDETERMINATE));
		}

		[Test(Description = "ToConclusion - 大量のステータス（パフォーマンステスト） - 正しい結果を返すこと")]
		public void ToConclusion_LargeNumberOfStatuses_ReturnsCorrectResult()
		{
			// Arrange
			var statuses = new List<VerificationStatus>();
			
			// 1000個のVALIDを追加
			statuses.AddRange(Enumerable.Repeat(VerificationStatus.VALID, 1000));
			
			// 1つのINVALIDを追加
			statuses.Add(VerificationStatus.INVALID);
			
			// さらに1000個のVALIDを追加
			statuses.AddRange(Enumerable.Repeat(VerificationStatus.VALID, 1000));

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - List型のコレクション - 正常に動作すること")]
		public void ToConclusion_ListCollection_WorksCorrectly()
		{
			// Arrange
			var statuses = new List<VerificationStatus>
			{
				VerificationStatus.VALID,
				VerificationStatus.INDETERMINATE,
				VerificationStatus.VALID
			};

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INDETERMINATE));
		}

		[Test(Description = "ToConclusion - IEnumerable（遅延実行） - 正常に動作すること")]
		public void ToConclusion_LazyEnumerable_WorksCorrectly()
		{
			// Arrange
			var statuses = GenerateStatuses();

			// Act
			var result = statuses.ToConclusion();

			// Assert
			Assert.That(result, Is.EqualTo(VerificationStatus.INVALID));
		}

		[Test(Description = "ToConclusion - 各デフォルト値での動作確認")]
		[TestCase(VerificationStatus.VALID)]
		[TestCase(VerificationStatus.INVALID)]
		[TestCase(VerificationStatus.INDETERMINATE)]
		public void ToConclusion_EmptyCollectionWithDifferentDefaults_ReturnsSpecifiedDefault(VerificationStatus defaultStatus)
		{
			// Arrange
			var emptyStatuses = new VerificationStatus[0];

			// Act
			var result = emptyStatuses.ToConclusion(defaultStatus);

			// Assert
			Assert.That(result, Is.EqualTo(defaultStatus));
		}

		[Test(Description = "ToConclusion - 順序が結果に影響しないこと")]
		public void ToConclusion_OrderDoesNotAffectResult()
		{
			// Arrange
			var statuses1 = new[]
			{
				VerificationStatus.INVALID,
				VerificationStatus.VALID,
				VerificationStatus.INDETERMINATE
			};

			var statuses2 = new[]
			{
				VerificationStatus.VALID,
				VerificationStatus.INDETERMINATE,
				VerificationStatus.INVALID
			};

			var statuses3 = new[]
			{
				VerificationStatus.INDETERMINATE,
				VerificationStatus.INVALID,
				VerificationStatus.VALID
			};

			// Act
			var result1 = statuses1.ToConclusion();
			var result2 = statuses2.ToConclusion();
			var result3 = statuses3.ToConclusion();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result1, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(result2, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(result3, Is.EqualTo(VerificationStatus.INVALID));
				Assert.That(result1, Is.EqualTo(result2));
				Assert.That(result2, Is.EqualTo(result3));
			});
		}

		// テスト用のヘルパーメソッド（遅延実行のテスト）
		private static IEnumerable<VerificationStatus> GenerateStatuses()
		{
			yield return VerificationStatus.VALID;
			yield return VerificationStatus.INDETERMINATE;
			yield return VerificationStatus.INVALID; // これが見つかった時点で結果が決まる
			yield return VerificationStatus.VALID;
		}
	}
}