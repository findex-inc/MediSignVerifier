using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using SignatureVerifier.Data;

namespace SignatureVerifier.Verifiers
{
	/// <summary>
	/// Token/MessageImprint 成功判定ロジックの4パターンテスト
	/// </summary>
	partial class ArchiveTimeStampVerifierTests
	{
		private readonly SignatureTimeStampVerifierTests.Fixtures _atsFixtures = new SignatureTimeStampVerifierTests.Fixtures();

		readonly string _atsTargetValueBase64 = @"PHhzOlNpZ25hdHVyZVZhbHVlIHhtbG5zOnhzPSJodHRwOi8vd3d3LnczLm9yZy8yMDAwLzA5L3htbGRzaWcjIiB4bWxuczp4c2k9Imh0dHA6Ly93d3cudzMub3JnLzIwMDEvWE1MU2NoZW1hLWluc3RhbmNlIiBJZD0iaWQwMGZhYzIzYy1TaWduYXR1cmVWYWx1ZSI+Q0UyakxEQndFYzFOSlJhb09aL1B2VGhJUjdFdU5yZzVVNU9raFhpcTdUK0E2RXJiMnd2K2xjYm5aV2ZtdGRlbTFCYUt6Y0k5a2syagpZcEc1bkc5c0lKTXE1K0FHakRzeloxMG1rc2h6ZzlMNDRGY2duQjRUZ1ZEMzJVNm8zNjFscVlYVWdJUEhwRDh1SU5HTnZNVmpSZENQCnE2MjA3ZXV2akxQMzVXeWYySGN2OWRtbVdTaUpKUTF5NlVkejZFS3hzczdiU0t4WlV3akFyZ2ZvV1czMUxvTlVGWnd0NHF3eUl1QjUKUmZLc0RhL2JpM3NqMWQ1QkdSRFZibW1DOEVZemN3anZYbGNSekJoNWE0cVJUNTQ5YWxjQWlTdTdjZGhUaFFjNFBONHlIaXNrbjU4ZApPK0xheDd5TjRQa245dkplYUdodFQ2V0YycGdGZ1g1R0Yyb2pIQT09CjwveHM6U2lnbmF0dXJlVmFsdWU+";

		private ArchiveTimeStampValidationData CreateAtsValidationData(byte[] targetValue, bool isNormalData)
		{
			var (tsaCert, pathData, trust, timeStamp) = _atsFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, isNormalData);

			var tsValidationData = new TimeStampValidationData("atsTS",
				timeStamp,
				null,
				targetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			return new ArchiveTimeStampValidationData("atsId", 0, tsValidationData, null);
		}

		/// <summary>
		/// パターン1: エラーなし → Token=VALID, MessageImprint=VALID
		/// </summary>
		[Test(Description = "アーカイブタイムスタンプ: エラーなし - Token/MessageImprint ともに VALID")]
		public void Verify_NoErrors_BothTokenAndMessageImprintValid()
		{
			var targetValue = _atsTargetValueBase64.ToBytes();
			var ats = CreateAtsValidationData(targetValue, true);

			var config = new VerificationConfig();

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.A);
			signature.SetupGet(m => m.ArchiveTimeStampValidationData).Returns(new[] { ats });

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new ArchiveTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Status, Is.EqualTo(VerificationStatus.VALID));

				var tokenItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenItem, Is.Not.Null, "Token は VALID であること");

				var messageImprintItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintItem, Is.Not.Null, "MessageImprint は VALID であること");
			});
		}

		/// <summary>
		/// パターン2: Tokenエラーのみ → MessageImprint=VALID
		/// </summary>
		[Test(Description = "アーカイブタイムスタンプ: Tokenエラーのみ - MessageImprint は VALID")]
		public void Verify_TokenErrorOnly_MessageImprintValid()
		{
			var targetValue = _atsTargetValueBase64.ToBytes();
			var ats = CreateAtsValidationData(targetValue, false);

			var config = new VerificationConfig();

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.A);
			signature.SetupGet(m => m.ArchiveTimeStampValidationData).Returns(new[] { ats });

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new ArchiveTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Null, "Token エラーがあるため Token VALID は報告されないこと");

				var tokenErrors = result.Items.Where(m => m.ItemName != "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(tokenErrors.Any(), Is.True, "Token に関するエラーが存在すること");

				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Not.Null, "MessageImprint は VALID であること");
			});
		}

		/// <summary>
		/// パターン3: MessageImprintエラーのみ → Token=VALID
		/// </summary>
		[Test(Description = "アーカイブタイムスタンプ: MessageImprintエラーのみ - Token は VALID")]
		public void Verify_MessageImprintErrorOnly_TokenValid()
		{
			var targetValue = _atsTargetValueBase64.ToBytes();
			var wrongTargetValue = new byte[] { 0x00, 0x01, 0x02, 0x03 };
			var (tsaCert, pathData, trust, timeStamp) = _atsFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, true);

			var config = new VerificationConfig();

			var tsValidationData = new TimeStampValidationData("atsTS",
				timeStamp,
				null,
				wrongTargetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var ats = new ArchiveTimeStampValidationData("atsId", 0, tsValidationData, null);

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.A);
			signature.SetupGet(m => m.ArchiveTimeStampValidationData).Returns(new[] { ats });

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new ArchiveTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Not.Null, "Token は VALID であること");

				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Null, "MessageImprint VALID は報告されないこと");

				var messageImprintError = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(messageImprintError, Is.Not.Null, "MessageImprint にエラーが存在すること");
			});
		}

		/// <summary>
		/// パターン4: 両方エラー → Token/MessageImprint ともに VALID でない
		/// </summary>
		[Test(Description = "アーカイブタイムスタンプ: 両方エラー - Token/MessageImprint ともに VALID でない")]
		public void Verify_BothErrors_NeitherTokenNorMessageImprintValid()
		{
			var targetValue = _atsTargetValueBase64.ToBytes();
			var wrongTargetValue = new byte[] { 0x00, 0x01, 0x02, 0x03 };
			var (tsaCert, pathData, trust, timeStamp) = _atsFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, false);

			var config = new VerificationConfig();

			var tsValidationData = new TimeStampValidationData("atsTS",
				timeStamp,
				null,
				wrongTargetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var ats = new ArchiveTimeStampValidationData("atsId", 0, tsValidationData, null);

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.A);
			signature.SetupGet(m => m.ArchiveTimeStampValidationData).Returns(new[] { ats });

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new ArchiveTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Status, Is.Not.EqualTo(VerificationStatus.VALID));

				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Null, "Token VALID は報告されないこと");

				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Null, "MessageImprint VALID は報告されないこと");

				var tokenErrors = result.Items.Where(m => m.ItemName != "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(tokenErrors.Any(), Is.True, "Token に関するエラーが存在すること");

				var messageImprintErrors = result.Items.Where(m => m.ItemName == "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(messageImprintErrors.Any(), Is.True, "MessageImprint にエラーが存在すること");
			});
		}
	}
}
