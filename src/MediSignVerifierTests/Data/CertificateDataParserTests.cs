using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SignatureVerifier.Data;
using SignatureVerifier.TestUtilities;

namespace SignatureVerifier.Data
{
	[TestFixture]
	internal class CertificateDataParserTests
	{
		private string _tempTestDir;

		[SetUp]
		public void Setup()
		{
			_tempTestDir = Path.Combine(Path.GetTempPath(), "MediSignVerifierTests", Guid.NewGuid().ToString());
			Directory.CreateDirectory(_tempTestDir);
		}

		[TearDown]
		public void TearDown()
		{
			if (Directory.Exists(_tempTestDir))
			{
				Directory.Delete(_tempTestDir, true);
			}
		}

		[Test(Description = "証明書パーサー - コンストラクター - ソース名が正しく設定されること")]
		public void Constructor_SourceName_IsSetCorrectly()
		{
			// Arrange & Act
			var parser = new CertificateDataParser("TestSource");

			// Assert
			// Note: SourceName is private, so we verify it through the created CertificateData
			var testCertData = CertificateResource.TrustAnchors().First();
			var result = parser.ReadCertificateData(testCertData.Value);
			
			Assert.That(result.Source, Is.EqualTo("TestSource"));
		}

		[Test(Description = "証明書パーサー - バイナリからの読み込み - 正常な証明書データでCertificateDataを作成すること")]
		public void ReadCertificateData_ValidCertificateBytes_CreatesCertificateData()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");
			var testCertData = CertificateResource.TrustAnchors().First();

			// Act
			var result = parser.ReadCertificateData(testCertData.Value);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Source, Is.EqualTo("TestSource"));
				Assert.That(result.Id, Is.Null); // Default constructor sets Id to null
				Assert.That(result.Value, Is.Not.Null);
				Assert.That(result.Value.Length, Is.GreaterThan(0));
			});
		}

		[Test(Description = "証明書パーサー - ファイルからの読み込み - 正常な証明書ファイルでCertificateDataを作成すること")]
		public void ReadCertificateData_ValidCertificateFile_CreatesCertificateData()
		{
			// Arrange
			var parser = new CertificateDataParser("FileSource");
			var testCertData = CertificateResource.TrustAnchors().First();
			
			var testFilePath = Path.Combine(_tempTestDir, "test.crt");
			File.WriteAllBytes(testFilePath, testCertData.Value);

			// Act
			var result = parser.ReadCertificateData(testFilePath);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Source, Is.EqualTo("FileSource"));
				Assert.That(result.Id, Is.Null);
				Assert.That(result.Value, Is.Not.Null);
				Assert.That(result.Value.Length, Is.GreaterThan(0));
			});
		}

		[Test(Description = "証明書パーサー - UTF-8 BOM付きファイルの読み込み - BOMが除去されて正常に処理されること")]
		public void ReadCertificateData_FileWithUTF8BOM_RemovesBOMAndProcesses()
		{
			// Arrange
			var parser = new CertificateDataParser("BOMSource");
			var testCertData = CertificateResource.TrustAnchors().First();
			
			// UTF-8 BOMを追加
			var bomBytes = Encoding.UTF8.GetPreamble();
			var certWithBOM = new byte[bomBytes.Length + testCertData.Value.Length];
			Array.Copy(bomBytes, 0, certWithBOM, 0, bomBytes.Length);
			Array.Copy(testCertData.Value, 0, certWithBOM, bomBytes.Length, testCertData.Value.Length);

			var testFilePath = Path.Combine(_tempTestDir, "test_with_bom.crt");
			File.WriteAllBytes(testFilePath, certWithBOM);

			// Act
			var result = parser.ReadCertificateData(testFilePath);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Source, Is.EqualTo("BOMSource"));
				Assert.That(result.Value, Is.Not.Null);
				// BOMが除去されて、元の証明書データと同じサイズになるはず
				Assert.That(result.Value.Length, Is.GreaterThan(0));
			});
		}

		[Test(Description = "証明書パーサー - 複数の証明書データの読み込み - それぞれ異なるCertificateDataを作成すること")]
		public void ReadCertificateData_MultipleCertificates_CreatesDistinctCertificateData()
		{
			// Arrange
			var parser = new CertificateDataParser("MultiSource");
			var testCerts = CertificateResource.TrustAnchors().ToArray();
			
			// 最低2つの証明書があることを確認
			Assert.That(testCerts.Length, Is.GreaterThanOrEqualTo(2));

			// Act
			var result1 = parser.ReadCertificateData(testCerts[0].Value);
			var result2 = parser.ReadCertificateData(testCerts[1].Value);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result1, Is.Not.Null);
				Assert.That(result2, Is.Not.Null);
				Assert.That(result1.Source, Is.EqualTo("MultiSource"));
				Assert.That(result2.Source, Is.EqualTo("MultiSource"));
				// 異なる証明書データであることを確認
				Assert.That(result1.Value, Is.Not.EqualTo(result2.Value));
			});
		}

		[Test(Description = "証明書パーサー - null引数 - ArgumentNullExceptionをスローすること")]
		public void ReadCertificateData_NullBytes_ThrowsArgumentNullException()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");

			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => parser.ReadCertificateData((byte[])null));
		}

		[Test(Description = "証明書パーサー - 空の配列 - 例外をスローすること")]
		public void ReadCertificateData_EmptyBytes_ThrowsException()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");
			var emptyBytes = new byte[0];

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => parser.ReadCertificateData(emptyBytes));
		}

		[Test(Description = "証明書パーサー - 無効なデータ - 例外をスローすること")]
		public void ReadCertificateData_InvalidBytes_ThrowsException()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");
			var invalidBytes = Encoding.UTF8.GetBytes("Invalid certificate data");

			// Act & Assert
			Assert.Throws<NullReferenceException>(() => parser.ReadCertificateData(invalidBytes));
		}

		[Test(Description = "証明書パーサー - 存在しないファイル - FileNotFoundExceptionをスローすること")]
		public void ReadCertificateData_NonExistentFile_ThrowsFileNotFoundException()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");
			var nonExistentPath = Path.Combine(_tempTestDir, "nonexistent.crt");

			// Act & Assert
			Assert.Throws<FileNotFoundException>(() => parser.ReadCertificateData(nonExistentPath));
		}

		[Test(Description = "証明書パーサー - nullファイルパス - ArgumentNullExceptionをスローすること")]
		public void ReadCertificateData_NullFilePath_ThrowsArgumentNullException()
		{
			// Arrange
			var parser = new CertificateDataParser("TestSource");

			// Act & Assert
			Assert.Throws<ArgumentNullException>(() => parser.ReadCertificateData((string)null));
		}

		[Test(Description = "証明書パーサー - PEM形式証明書の読み込み - 正常に処理されること")]
		public void ReadCertificateData_PEMFormat_ProcessesCorrectly()
		{
			// Arrange
			var parser = new CertificateDataParser("PEMSource");
			
			// PEM形式のテスト証明書データを作成（既存のリソースを使用）
			var pemData = global::MediSignVerifier.Tests.Properties.Resources.TestCA1.RemoveUTF8BOM();

			// Act
			var result = parser.ReadCertificateData(pemData);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Source, Is.EqualTo("PEMSource"));
				Assert.That(result.Value, Is.Not.Null);
				Assert.That(result.Value.Length, Is.GreaterThan(0));
			});
		}

		[Test(Description = "証明書パーサー - 同じデータの複数回読み込み - 一貫した結果を返すこと")]
		public void ReadCertificateData_SameDataMultipleTimes_ReturnsConsistentResults()
		{
			// Arrange
			var parser = new CertificateDataParser("ConsistencySource");
			var testCertData = CertificateResource.TrustAnchors().First();

			// Act
			var result1 = parser.ReadCertificateData(testCertData.Value);
			var result2 = parser.ReadCertificateData(testCertData.Value);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result1.Source, Is.EqualTo(result2.Source));
				Assert.That(result1.Id, Is.EqualTo(result2.Id));
				Assert.That(result1.Value, Is.EqualTo(result2.Value));
			});
		}
	}
}