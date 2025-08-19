using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SignatureVerifier.Data
{
	[TestFixture]
	internal class EnumrableExtensionsTests
	{
		[Test(Description = "AddIfNotContaints - 存在しない要素を追加 - 要素が追加されること")]
		public void AddIfNotContaints_NonExistentElement_AddsElement()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };
			var newElement = 4;

			// Act
			var result = source.AddIfNotContaints(newElement).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(4));
				Assert.That(result, Does.Contain(newElement));
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
			});
		}

		[Test(Description = "AddIfNotContaints - 既存要素を追加 - 重複せず元の要素数を維持すること")]
		public void AddIfNotContaints_ExistingElement_DoesNotAddDuplicate()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };
			var existingElement = 2;

			// Act
			var result = source.AddIfNotContaints(existingElement).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(3));
				Assert.That(result.Count(x => x == existingElement), Is.EqualTo(1));
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
			});
		}

		[Test(Description = "AddIfNotContaints - 空のコレクション - 新しい要素が追加されること")]
		public void AddIfNotContaints_EmptyCollection_AddsNewElement()
		{
			// Arrange
			var source = new int[0];
			var newElement = 1;

			// Act
			var result = source.AddIfNotContaints(newElement).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(1));
				Assert.That(result[0], Is.EqualTo(newElement));
			});
		}

		[Test(Description = "AddIfNotContaints - null値を追加 - null値が正常に処理されること")]
		public void AddIfNotContaints_NullValue_HandlesNullCorrectly()
		{
			// Arrange
			var source = new string[] { "a", "b", "c" };
			string nullValue = null;

			// Act
			var result = source.AddIfNotContaints(nullValue).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(4));
				Assert.That(result, Does.Contain(nullValue));
			});
		}

		[Test(Description = "AddRangeIfNotContaints - 新しい要素の範囲を追加 - 全ての新しい要素が追加されること")]
		public void AddRangeIfNotContaints_NewElementRange_AddsAllNewElements()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };
			var newElements = new[] { 4, 5, 6 };

			// Act
			var result = source.AddRangeIfNotContaints(newElements).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(6));
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
				Assert.That(result, Does.Contain(4));
				Assert.That(result, Does.Contain(5));
				Assert.That(result, Does.Contain(6));
			});
		}

		[Test(Description = "AddRangeIfNotContaints - 一部既存の要素範囲 - 新しい要素のみが追加されること")]
		public void AddRangeIfNotContaints_PartiallyExistingRange_AddsOnlyNewElements()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };
			var elementsToAdd = new[] { 2, 3, 4, 5 }; // 2,3は既存

			// Act
			var result = source.AddRangeIfNotContaints(elementsToAdd).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(5)); // 元の3個 + 新しい2個
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
				Assert.That(result, Does.Contain(4));
				Assert.That(result, Does.Contain(5));
				Assert.That(result.Count(x => x == 2), Is.EqualTo(1)); // 重複なし
				Assert.That(result.Count(x => x == 3), Is.EqualTo(1)); // 重複なし
			});
		}

		[Test(Description = "AddRangeIfNotContaints - 空の範囲を追加 - 元のコレクションがそのまま返されること")]
		public void AddRangeIfNotContaints_EmptyRange_ReturnsOriginalCollection()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };
			var emptyRange = new int[0];

			// Act
			var result = source.AddRangeIfNotContaints(emptyRange).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(3));
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
			});
		}

		[Test(Description = "AddRangeIfNotContaints - 空のソースに範囲追加 - 範囲の全要素が追加されること")]
		public void AddRangeIfNotContaints_EmptySourceWithRange_AddsAllRangeElements()
		{
			// Arrange
			var source = new int[0];
			var range = new[] { 1, 2, 3 };

			// Act
			var result = source.AddRangeIfNotContaints(range).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(3));
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
			});
		}

		[Test(Description = "ToArrayOrNull - 要素がある場合 - 配列を返すこと")]
		public void ToArrayOrNull_WithElements_ReturnsArray()
		{
			// Arrange
			var source = new[] { 1, 2, 3 };

			// Act
			var result = source.ToArrayOrNull();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Length, Is.EqualTo(3));
				Assert.That(result, Is.EqualTo(new[] { 1, 2, 3 }));
			});
		}

		[Test(Description = "ToArrayOrNull - 空のコレクション - nullを返すこと")]
		public void ToArrayOrNull_EmptyCollection_ReturnsNull()
		{
			// Arrange
			var source = new int[0];

			// Act
			var result = source.ToArrayOrNull();

			// Assert
			Assert.That(result, Is.Null);
		}

		[Test(Description = "ToArrayOrNull - 単一要素 - 単一要素の配列を返すこと")]
		public void ToArrayOrNull_SingleElement_ReturnsSingleElementArray()
		{
			// Arrange
			var source = new[] { 42 };

			// Act
			var result = source.ToArrayOrNull();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result, Is.Not.Null);
				Assert.That(result.Length, Is.EqualTo(1));
				Assert.That(result[0], Is.EqualTo(42));
			});
		}

		[Test(Description = "AddIfNotContaints - 文字列型での動作 - 正常に動作すること")]
		public void AddIfNotContaints_StringType_WorksCorrectly()
		{
			// Arrange
			var source = new[] { "apple", "banana", "cherry" };
			var newElement = "date";

			// Act
			var result = source.AddIfNotContaints(newElement).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(4));
				Assert.That(result, Does.Contain("apple"));
				Assert.That(result, Does.Contain("banana"));
				Assert.That(result, Does.Contain("cherry"));
				Assert.That(result, Does.Contain("date"));
			});
		}

		[Test(Description = "AddRangeIfNotContaints - カスタムオブジェクト型 - 正常に動作すること")]
		public void AddRangeIfNotContaints_CustomObjectType_WorksCorrectly()
		{
			// Arrange
			var obj1 = new TestObject { Id = 1, Name = "Test1" };
			var obj2 = new TestObject { Id = 2, Name = "Test2" };
			var obj3 = new TestObject { Id = 3, Name = "Test3" };
			var obj4 = new TestObject { Id = 4, Name = "Test4" };

			var source = new[] { obj1, obj2 };
			var elementsToAdd = new[] { obj2, obj3, obj4 }; // obj2は既存

			// Act
			var result = source.AddRangeIfNotContaints(elementsToAdd).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(4)); // obj1, obj2, obj3, obj4
				Assert.That(result, Does.Contain(obj1));
				Assert.That(result, Does.Contain(obj2));
				Assert.That(result, Does.Contain(obj3));
				Assert.That(result, Does.Contain(obj4));
			});
		}

		[Test(Description = "AddRangeIfNotContaints - 重複のある範囲入力 - 重複を除去して追加すること")]
		public void AddRangeIfNotContaints_RangeWithDuplicates_RemovesDuplicatesAndAdds()
		{
			// Arrange
			var source = new[] { 1, 2 };
			var rangeWithDuplicates = new[] { 2, 3, 3, 4, 4, 5 };

			// Act
			var result = source.AddRangeIfNotContaints(rangeWithDuplicates).ToArray();

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(result.Length, Is.EqualTo(5)); // 1, 2, 3, 4, 5
				Assert.That(result, Does.Contain(1));
				Assert.That(result, Does.Contain(2));
				Assert.That(result, Does.Contain(3));
				Assert.That(result, Does.Contain(4));
				Assert.That(result, Does.Contain(5));
				Assert.That(result.Count(x => x == 2), Is.EqualTo(1));
				Assert.That(result.Count(x => x == 3), Is.EqualTo(1));
				Assert.That(result.Count(x => x == 4), Is.EqualTo(1));
			});
		}

		// テスト用のクラス
		private class TestObject
		{
			public int Id { get; set; }
			public string Name { get; set; }

			public override bool Equals(object obj)
			{
				return obj is TestObject other && Id == other.Id && Name == other.Name;
			}

			public override int GetHashCode()
			{
				return Id.GetHashCode() ^ (Name?.GetHashCode() ?? 0);
			}
		}
	}
}