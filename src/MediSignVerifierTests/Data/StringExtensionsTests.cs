using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace SignatureVerifier.Data
{
	[TestFixture]
	internal class StringExtensionsTests
	{
		[Test(Description = "ToBytes - 有効なBase64文字列 - 正しいバイト配列を返すこと")]
		public void ToBytes_ValidBase64String_ReturnsCorrectByteArray()
		{
			// Arrange
			var originalData = Encoding.UTF8.GetBytes("Test data");
			var base64String = Convert.ToBase64String(originalData);

			// Act
			var result = base64String.ToBytes();

			// Assert
			Assert.That(result, Is.EqualTo(originalData));
		}

		[Test(Description = "ToBytes - 空文字列 - 空のバイト配列を返すこと")]
		public void ToBytes_EmptyString_ReturnsEmptyByteArray()
		{
			// Arrange
			var emptyString = "";

			// Act
			var result = emptyString.ToBytes();

			// Assert
			Assert.That(result, Is.Not.Null);
			Assert.That(result.Length, Is.EqualTo(0));
		}

		[Test(Description = "ToBytes - 無効なBase64文字列 - FormatExceptionをスローすること")]
		public void ToBytes_InvalidBase64String_ThrowsFormatException()
		{
			// Arrange
			var invalidBase64 = "Invalid@Base64#String!";

			// Act & Assert
			Assert.Throws<FormatException>(() => invalidBase64.ToBytes());
		}

		[Test(Description = "ToBytes - null文字列 - ArgumentNullExceptionをスローすること")]
		public void ToBytes_NullString_ThrowsArgumentNullException()
		{
			// Arrange
			string nullString = null;

			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => nullString.ToBytes());
		}

		[Test(Description = "ToBase64String - バイト配列 - 正しいBase64文字列を返すこと")]
		public void ToBase64String_ByteArray_ReturnsCorrectBase64String()
		{
			// Arrange
			var data = Encoding.UTF8.GetBytes("Test data");
			var expected = Convert.ToBase64String(data);

			// Act
			var result = data.ToBase64String();

			// Assert
			Assert.That(result, Is.EqualTo(expected));
		}

		[Test(Description = "ToBase64String - 空のバイト配列 - 空文字列を返すこと")]
		public void ToBase64String_EmptyByteArray_ReturnsEmptyString()
		{
			// Arrange
			var emptyBytes = new byte[0];

			// Act
			var result = emptyBytes.ToBase64String();

			// Assert
			Assert.That(result, Is.EqualTo(""));
		}

		[Test(Description = "ToBase64String - nullバイト配列 - ArgumentNullExceptionをスローすること")]
		public void ToBase64String_NullByteArray_ThrowsArgumentNullException()
		{
			// Arrange
			byte[] nullBytes = null;

			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => nullBytes.ToBase64String());
		}

		[Test(Description = "ToByteArray - Stream - 正しいバイト配列を返すこと")]
		public void ToByteArray_Stream_ReturnsCorrectByteArray()
		{
			// Arrange
			var testData = Encoding.UTF8.GetBytes("Test stream data");
			using (var stream = new MemoryStream(testData))
			{
				// Act
				var result = stream.ToByteArray();

				// Assert
				Assert.That(result, Is.EqualTo(testData));
			}
		}

		[Test(Description = "ToByteArray - 空のStream - 空のバイト配列を返すこと")]
		public void ToByteArray_EmptyStream_ReturnsEmptyByteArray()
		{
			// Arrange
			using (var emptyStream = new MemoryStream())
			{
				// Act
				var result = emptyStream.ToByteArray();

				// Assert
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Length, Is.EqualTo(0));
			}
		}

		[Test(Description = "ToByteArray - nullStream - NullReferenceExceptionをスローすること")]
		public void ToByteArray_NullStream_ThrowsNullReferenceException()
		{
			// Arrange
			Stream nullStream = null;

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => nullStream.ToByteArray());
		}

		[Test(Description = "ToHexString - バイト配列 - 正しい16進文字列を返すこと")]
		public void ToHexString_ByteArray_ReturnsCorrectHexString()
		{
			// Arrange
			var bytes = new byte[] { 0x00, 0x10, 0xAB, 0xFF };
			var expected = "0010ABFF";

			// Act
			var result = bytes.ToHexString();

			// Assert
			Assert.That(result, Is.EqualTo(expected));
		}

		[Test(Description = "ToHexString - 空のバイト配列 - 空文字列を返すこと")]
		public void ToHexString_EmptyByteArray_ReturnsEmptyString()
		{
			// Arrange
			var emptyBytes = new byte[0];

			// Act
			var result = emptyBytes.ToHexString();

			// Assert
			Assert.That(result, Is.EqualTo(""));
		}

		[Test(Description = "ToHexString - nullバイト配列 - NullReferenceExceptionをスローすること")]
		public void ToHexString_NullByteArray_ThrowsNullReferenceException()
		{
			// Arrange
			byte[] nullBytes = null;

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => nullBytes.ToHexString());
		}

		[Test(Description = "PaddingHex - 偶数桁の数値文字列 - 00プレフィックスを追加すること")]
		public void PaddingHex_EvenDigitNumericString_Adds00Prefix()
		{
			// Arrange
			var hexString = "1234";

			// Act
			var result = hexString.PaddingHex();

			// Assert
			Assert.That(result, Is.EqualTo("001234"));
		}

		[Test(Description = "PaddingHex - 奇数桁の文字列 - 0プレフィックスを追加すること")]
		public void PaddingHex_OddDigitString_Adds0Prefix()
		{
			// Arrange
			var hexString = "ABC";

			// Act
			var result = hexString.PaddingHex();

			// Assert
			Assert.That(result, Is.EqualTo("0ABC"));
		}

		[Test(Description = "PaddingHex - 偶数桁の非数値文字列 - そのまま返すこと")]
		public void PaddingHex_EvenDigitNonNumericString_ReturnsAsIs()
		{
			// Arrange
			var hexString = "ABCD";

			// Act
			var result = hexString.PaddingHex();

			// Assert
			Assert.That(result, Is.EqualTo("ABCD"));
		}

		[Test(Description = "PaddingHex - 空文字列 - そのまま返すこと")]
		public void PaddingHex_EmptyString_ReturnsAsIs()
		{
			// Arrange
			var emptyString = "";

			// Act
			var result = emptyString.PaddingHex();

			// Assert
			Assert.That(result, Is.EqualTo(""));
		}

		[Test(Description = "PaddingHex - null文字列 - NullReferenceExceptionをスローすること")]
		public void PaddingHex_NullString_ThrowsNullReferenceException()
		{
			// Arrange
			string nullString = null;

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => nullString.PaddingHex());
		}

		[Test(Description = "RemoveUTF8BOM - BOM付きバイト配列 - BOMを除去すること")]
		public void RemoveUTF8BOM_BytesWithBOM_RemovesBOM()
		{
			// Arrange
			var originalData = Encoding.UTF8.GetBytes("Test data");
			var bom = Encoding.UTF8.GetPreamble();
			var dataWithBom = new byte[bom.Length + originalData.Length];
			Array.Copy(bom, 0, dataWithBom, 0, bom.Length);
			Array.Copy(originalData, 0, dataWithBom, bom.Length, originalData.Length);

			// Act
			var result = dataWithBom.RemoveUTF8BOM();

			// Assert
			Assert.That(result, Is.EqualTo(originalData));
		}

		[Test(Description = "RemoveUTF8BOM - BOMなしバイト配列 - そのまま返すこと")]
		public void RemoveUTF8BOM_BytesWithoutBOM_ReturnsAsIs()
		{
			// Arrange
			var originalData = Encoding.UTF8.GetBytes("Test data");

			// Act
			var result = originalData.RemoveUTF8BOM();

			// Assert
			Assert.That(result, Is.SameAs(originalData));
		}

		[Test(Description = "RemoveUTF8BOM - 短いバイト配列 - そのまま返すこと")]
		public void RemoveUTF8BOM_ShortByteArray_ReturnsAsIs()
		{
			// Arrange
			var shortData = new byte[] { 0x01, 0x02 }; // BOMより短い

			// Act
			var result = shortData.RemoveUTF8BOM();

			// Assert
			Assert.That(result, Is.SameAs(shortData));
		}

		[Test(Description = "RemoveUTF8BOM - 空のバイト配列 - そのまま返すこと")]
		public void RemoveUTF8BOM_EmptyByteArray_ReturnsAsIs()
		{
			// Arrange
			var emptyData = new byte[0];

			// Act
			var result = emptyData.RemoveUTF8BOM();

			// Assert
			Assert.That(result, Is.SameAs(emptyData));
		}

		[Test(Description = "RemoveUTF8BOM - nullバイト配列 - NullReferenceExceptionをスローすること")]
		public void RemoveUTF8BOM_NullByteArray_ThrowsNullReferenceException()
		{
			// Arrange
			byte[] nullBytes = null;

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => nullBytes.RemoveUTF8BOM());
		}

		[Test(Description = "ToBytes・ToBase64String - 往復変換 - 元のデータと一致すること")]
		public void RoundTripConversion_ToBytes_ToBase64String_ReturnsOriginalData()
		{
			// Arrange
			var originalData = Encoding.UTF8.GetBytes("Round trip test data");

			// Act
			var base64String = originalData.ToBase64String();
			var result = base64String.ToBytes();

			// Assert
			Assert.That(result, Is.EqualTo(originalData));
		}

		[Test(Description = "ToHexString - 複雑なバイトパターン - 正しい形式を返すこと")]
		public void ToHexString_ComplexBytePattern_ReturnsCorrectFormat()
		{
			// Arrange
			var bytes = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

			// Act
			var result = bytes.ToHexString();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(512)); // 256 * 2
				Assert.That(result, Does.StartWith("00"));
				Assert.That(result, Does.EndWith("FF"));
				Assert.That(result, Does.Match(@"^[0-9A-F]+$")); // 16進文字のみ
			});
		}
	}
}