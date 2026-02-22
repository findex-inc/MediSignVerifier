using System;
using System.Linq;
using Moq;
using NUnit.Framework;
using SignatureVerifier.Data;

namespace SignatureVerifier.Verifiers
{
	/// <summary>
	/// Token/MessageImprint 成功判定ロジックの4パターンテスト
	/// </summary>
	partial class SignatureTimeStampVerifierTests
	{
		/// <summary>
		/// パターン1: エラーなし → Token=VALID, MessageImprint=VALID
		/// </summary>
		[Test(Description = "署名タイムスタンプ: エラーなし - Token/MessageImprint ともに VALID")]
		public void Verify_NoErrors_BothTokenAndMessageImprintValid()
		{
			var targetValue = _targetValueBase64.ToBytes();
			var (tsaCert, pathData, trust, timeStamp) = _timestampFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, true);

			var config = new VerificationConfig();

			var data = new TimeStampValidationData("sigTS",
				timeStamp,
				null,
				targetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.XL);
			signature.SetupGet(m => m.SignatureTimeStampValidationData).Returns(data);

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new SignatureTimeStampVerifier(config);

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
		/// パターン2: Tokenエラーのみ（TSA証明書期限切れ）→ Token=INVALID相当, MessageImprint=VALID
		/// </summary>
		[Test(Description = "署名タイムスタンプ: Tokenエラーのみ - MessageImprint は VALID")]
		public void Verify_TokenErrorOnly_MessageImprintValid()
		{
			var targetValue = _targetValueBase64.ToBytes();
			var (tsaCert, pathData, trust, timeStamp) = _timestampFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, false);

			var config = new VerificationConfig();

			var data = new TimeStampValidationData("sigTS",
				timeStamp,
				null,
				targetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.XL);
			signature.SetupGet(m => m.SignatureTimeStampValidationData).Returns(data);

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new SignatureTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				// Tokenに関するエラーが存在するため、Token の VALID は報告されない
				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Null, "Token エラーがあるため Token VALID は報告されないこと");

				// Tokenに関するエラー（TSA証明書等）が存在すること
				var tokenErrors = result.Items.Where(m => m.ItemName != "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(tokenErrors.Any(), Is.True, "Token に関するエラーが存在すること");

				// MessageImprint のエラーはないため VALID が報告される
				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Not.Null, "MessageImprint は VALID であること");
			});
		}

		/// <summary>
		/// パターン3: MessageImprintエラーのみ（ハッシュ不一致）→ Token=VALID, MessageImprint=INVALID
		/// </summary>
		[Test(Description = "署名タイムスタンプ: MessageImprintエラーのみ - Token は VALID")]
		public void Verify_MessageImprintErrorOnly_TokenValid()
		{
			var targetValue = _targetValueBase64.ToBytes();
			var wrongTargetValue = new byte[] { 0x00, 0x01, 0x02, 0x03 };
			var (tsaCert, pathData, trust, timeStamp) = _timestampFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, true);

			var config = new VerificationConfig();

			// targetValue を誤った値にすることで MessageImprint エラーを発生させる
			var data = new TimeStampValidationData("sigTS",
				timeStamp,
				null,
				wrongTargetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.XL);
			signature.SetupGet(m => m.SignatureTimeStampValidationData).Returns(data);

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new SignatureTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				// MessageImprint 以外のエラーがないため Token は VALID
				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Not.Null, "Token は VALID であること");

				// MessageImprint のエラーがあるため VALID は報告されない
				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Null, "MessageImprint VALID は報告されないこと");

				// MessageImprint エラーが存在すること
				var messageImprintError = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(messageImprintError, Is.Not.Null, "MessageImprint にエラーが存在すること");
			});
		}

		/// <summary>
		/// パターン4: 両方エラー（TSA証明書期限切れ + ハッシュ不一致）→ Token=INVALID相当, MessageImprint=INVALID
		/// </summary>
		[Test(Description = "署名タイムスタンプ: 両方エラー - Token/MessageImprint ともに VALID でない")]
		public void Verify_BothErrors_NeitherTokenNorMessageImprintValid()
		{
			var targetValue = _targetValueBase64.ToBytes();
			var wrongTargetValue = new byte[] { 0x00, 0x01, 0x02, 0x03 };
			var (tsaCert, pathData, trust, timeStamp) = _timestampFixtures.GetTestTSAData(DateTime.UtcNow, targetValue, false);

			var config = new VerificationConfig();

			// 期限切れ証明書 + 誤った targetValue で両方のエラーを発生させる
			var data = new TimeStampValidationData("sigTS",
				timeStamp,
				null,
				wrongTargetValue,
				tsaCert,
				pathData,
				Enumerable.Empty<TimeStampConvertException>());

			var signature = new Mock<ISignature>();
			signature.SetupGet(m => m.ESLevel).Returns(ESLevel.XL);
			signature.SetupGet(m => m.SignatureTimeStampValidationData).Returns(data);

			var doc = new Mock<ISignedDocument>();
			doc.SetupGet(m => m.Signatures).Returns(new[] { signature.Object });

			IVerifier target = new SignatureTimeStampVerifier(config);

			//Act
			var result = target.Verify(doc.Object, DateTime.Now);

			//Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Status, Is.Not.EqualTo(VerificationStatus.VALID));

				// Token VALID は報告されない
				var tokenValidItem = result.Items.FirstOrDefault(m => m.ItemName == "タイムスタンプトークン" && m.Status == VerificationStatus.VALID);
				Assert.That(tokenValidItem, Is.Null, "Token VALID は報告されないこと");

				// MessageImprint VALID は報告されない
				var messageImprintValidItem = result.Items.FirstOrDefault(m => m.ItemName == "MessageImprint値" && m.Status == VerificationStatus.VALID);
				Assert.That(messageImprintValidItem, Is.Null, "MessageImprint VALID は報告されないこと");

				// 両方にエラーが存在すること
				var tokenErrors = result.Items.Where(m => m.ItemName != "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(tokenErrors.Any(), Is.True, "Token に関するエラーが存在すること");

				var messageImprintErrors = result.Items.Where(m => m.ItemName == "MessageImprint値" && m.Status != VerificationStatus.VALID);
				Assert.That(messageImprintErrors.Any(), Is.True, "MessageImprint にエラーが存在すること");
			});
		}
	}
}
