using Ph.BasePackage.Core;
using Ph.Import.Core.Services;

namespace Ph.Import.Tests
{
    [TestClass]
    public class ContentEqualityComparerTests
    {
        private readonly ContentEqualityComparer comparer = new();

        private class TestContent : INewContent
        {
            public TestContent(string id, string title = "", bool isDeleted = false)
            {
                Identifier = id;
                Title = title;
                IsDeleted = isDeleted;
            }

            public string Identifier { get; }
            public string Title { get; }
            public bool IsDeleted { get; }
        }

        [TestMethod]
        public void Equals_SameReference_ReturnsTrue()
        {
            var a = new TestContent("ABC");
            Assert.IsTrue(comparer.Equals(a, a));
        }

        [TestMethod]
        public void Equals_BothNull_ReturnsTrue()
        {
            Assert.IsTrue(comparer.Equals(null, null));
        }

        [TestMethod]
        public void Equals_OneNull_ReturnsFalse()
        {
            var a = new TestContent("ABC");
            Assert.IsFalse(comparer.Equals(a, null));
            Assert.IsFalse(comparer.Equals(null, a));
        }

        [TestMethod]
        public void Equals_SameIdentifier_DifferentInstances_ReturnsTrue()
        {
            var a = new TestContent("abc");
            var b = new TestContent("ABC");
            Assert.IsTrue(comparer.Equals(a, b));
        }

        [TestMethod]
        public void Equals_DifferentIdentifier_ReturnsFalse()
        {
            var a = new TestContent("id1");
            var b = new TestContent("id2");
            Assert.IsFalse(comparer.Equals(a, b));
        }

        [TestMethod]
        public void GetHashCode_Null_ReturnsZero()
        {
            // even though DisallowNull is applied, method guards against null
            // so we expect 0
            Assert.AreEqual(0, comparer.GetHashCode(null!));
        }

        [TestMethod]
        public void GetHashCode_CaseInsensitive_IsConsistent()
        {
            var lower = new TestContent("content");
            var upper = new TestContent("CONTENT");

            int hl = comparer.GetHashCode(lower);
            int hu = comparer.GetHashCode(upper);

            Assert.AreEqual(hl, hu, "Hash codes should match ignoring case");
        }

        [TestMethod]
        public void GetHashCode_IdentifierNullOrEmpty_ReturnsZero()
        {
            var emptyId = new TestContent(null!);
            var blankId = new TestContent(string.Empty);

            Assert.AreEqual(0, comparer.GetHashCode(emptyId));
            Assert.AreEqual(0, comparer.GetHashCode(blankId));
        }

    }
}
