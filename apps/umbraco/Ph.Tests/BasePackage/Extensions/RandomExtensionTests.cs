using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass]
    public class RandomExtensionTests
    {
        #region RandomElement Tests

        [TestMethod]
        public void RandomElement_WithNonEmptyList_ReturnsElementInList()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };
            var rnd = new Random(42); // Fixed seed for determinism

            // Act
            var result = list.RandomElement(rnd);

            // Assert
            Assert.Contains(result, list, "The returned element should be in the original list.");
        }

        [TestMethod]
        public void RandomElement_WithSingleElement_ReturnsThatElement()
        {
            // Arrange
            var list = new List<string> { "only" };
            var rnd = new Random();

            // Act
            var result = list.RandomElement(rnd);

            // Assert
            Assert.AreEqual("only", result, "The returned element should be the only element in the list.");
        }

        [TestMethod]
        public void RandomElement_WithEmptyList_ReturnsDefault()
        {
            // Arrange
            var list = new List<double>();
            var rnd = new Random();

            // Act & Assert
            Assert.IsTrue(list.RandomElement(rnd).Equals(default), "The default value should be returned.");
        }

        [TestMethod]
        public void RandomElement_WithNullEnumerable_ReturnsDefault()
        {
            // Arrange
            List<int> list = null!;
            var rnd = new Random();

            // Act & Assert
            Assert.IsTrue(list.RandomElement(rnd).Equals(default), "The default value should be returned.");
        }

        #endregion

        #region RandomElements Tests

        [TestMethod]
        [DataRow(0, new int[] { })]
        [DataRow(0, new int[] { 1, 2, 3 })]
        [DataRow(2, new int[] { 1, 2, 3 })]
        [DataRow(5, new int[] { 1, 2, 3 })]
        public void RandomElements_WithVariousMax_ReturnsCorrectNumberOfElements(int max, int[] sourceArray)
        {
            // Arrange
            var source = sourceArray.ToList();
            var rnd = new Random(100); // Fixed seed for determinism

            // Act
            var result = source.RandomElements(max, rnd).ToList();

            // Assert
            int expectedCount = max > source.Count ? source.Count : max;
            Assert.HasCount(expectedCount, result, $"Expected {expectedCount} elements, but got {result.Count}.");

            foreach (var item in result)
            {
                Assert.Contains(item, source, "All returned elements should be from the original source.");
            }
        }

        [TestMethod]
        public void RandomElements_WithNegativeMax_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var source = new List<int> { 1, 2, 3 };
            var rnd = new Random();

            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => source.RandomElements(-1, rnd));
        }

        [TestMethod]
        public void RandomElements_WithNullSource_ThrowsArgumentNullException()
        {
            // Arrange
            List<int> source = null!;
            var rnd = new Random();

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => source.RandomElements(2, rnd));
        }

        [TestMethod]
        public void RandomElements_WithMaxZero_ReturnsEmpty()
        {
            // Arrange
            var source = new List<string> { "a", "b", "c" };
            var rnd = new Random();

            // Act
            var result = source.RandomElements(0, rnd);

            // Assert
            Assert.IsEmpty(result, "Expected 0 elements.");
        }

        [TestMethod]
        public void RandomElements_WithMaxGreaterThanCount_ReturnsAllElementsShuffled()
        {
            // Arrange
            var source = new List<char> { 'x', 'y', 'z' };
            var rnd = new Random(7); // Fixed seed

            // Act
            var result = source.RandomElements(5, rnd).ToList();

            // Assert
            Assert.HasCount(source.Count, result, "Expected all elements to be returned.");

            foreach (var item in result)
            {
                Assert.Contains(item, source, "All returned elements should be from the original source.");
            }

            // Check if the order is shuffled
            bool isShuffled = !result.SequenceEqual(source);
            Assert.IsTrue(isShuffled, "The elements should be shuffled.");
        }

        [TestMethod]
        public void RandomElements_WithExactMax_ReturnsAllElements()
        {
            var source = new List<int> { 10, 20, 30, 40 };
            var rnd = new Random(123);

            var result = source.RandomElements(4, rnd);

            Assert.HasCount(source.Count, result);
            CollectionAssert.AreEquivalent(source, result);
        }

        [TestMethod]
        public void RandomElements_WithEnumerableAndExactMax_ReturnsAllElementsInRandomizedOrder()
        {
            var source = Enumerable.Range(1, 4).Where(x => true);
            var rnd = new Random(123);

            var result = source.RandomElements(4, rnd);

            Assert.HasCount(4, result);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, result);
        }

        #endregion

        #region Shuffle Tests

        [TestMethod]
        public void Shuffle_WithNonEmptyList_ReturnsShuffledList()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };
            var rnd = new Random(999); // Fixed seed

            // Act
            var shuffled = list.Shuffle(rnd).ToList();

            // Assert
            CollectionAssert.AreEquivalent(list, shuffled, "Shuffled list should contain all original elements.");
            Assert.IsFalse(shuffled.SequenceEqual(list), "Shuffled list should have a different order.");
        }

        [TestMethod]
        public void Shuffle_WithSingleElement_ReturnsSameList()
        {
            // Arrange
            var list = new List<string> { "singleton" };
            var rnd = new Random();

            // Act
            var shuffled = list.Shuffle(rnd).ToList();

            // Assert
            CollectionAssert.AreEqual(list, shuffled, "Shuffled list with single element should be identical.");
        }

        [TestMethod]
        public void Shuffle_WithEmptyList_ReturnsEmptyList()
        {
            // Arrange
            var list = new List<double>();
            var rnd = new Random();

            // Act
            var shuffled = list.Shuffle(rnd).ToList();

            // Assert
            Assert.IsEmpty(shuffled, "Shuffled empty list should remain empty.");
        }

        [TestMethod]
        public void Shuffle_WithNullSource_ThrowsArgumentNullException()
        {
            // Arrange
            List<int> list = null!;
            var rnd = new Random();

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => list.Shuffle(rnd).ToList());
        }

        #endregion
    }
}
