using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Core
{
    /// <summary>
    /// Testing the <see cref="Paging{T}"/> class used for paginating a collection
    /// </summary>
    [TestClass()]
    public class PagingTests
    {
        /// <summary>
        /// Test the pagination starting on page one
        /// </summary>
        [TestMethod()]
        public void Paging_StartRangeTest()
        {
            Paging<int> paging = new(Enumerable.Range(0, 100), 12, 1);

            Assert.AreEqual(1, paging.CurrentPage);

            Assert.AreEqual(12, paging.PageSize);

            Assert.HasCount(paging.PageSize, paging.CurrentItems);

            Assert.HasCount(12, paging.CurrentItems);

            Assert.HasCount(100, paging.Items);

            Assert.IsTrue(paging.HasItems);

            Assert.AreEqual(paging.Items.Count(), paging.TotalItems);

            Assert.AreEqual(100, paging.TotalItems);

            Assert.IsTrue(paging.HasNextPage);

            Assert.IsFalse(paging.HasPreviousPage);

            Assert.IsTrue(paging.IsFirstPage);

            Assert.IsFalse(paging.IsLastPage);

            Assert.AreEqual(9, paging.TotalPages);

            Assert.AreEqual(1, paging.ResultStart);

            Assert.AreEqual(12, paging.ResultEnd);
        }

        /// <summary>
        /// Test pagination starting on last page of results
        /// </summary>
        [TestMethod]
        public void Paging_LastPageTest()
        {
            Paging<int> paging = new(Enumerable.Range(0, 100), 12, 9);

            Assert.AreEqual(9, paging.CurrentPage);

            Assert.HasCount(4, paging.CurrentItems);

            var items = Enumerable.Range(96, 4);

            CollectionAssert.AreEqual(items.ToList(), paging.CurrentItems.ToList());

            Assert.IsFalse(paging.HasNextPage);

            Assert.IsTrue(paging.HasPreviousPage);

            Assert.AreEqual(97, paging.ResultStart);

            Assert.AreEqual(100, paging.ResultEnd);

            Assert.AreEqual(9, paging.TotalPages);
        }

        /// <summary>
        /// If the page size is larger than the pages it should use safe defaults
        /// </summary>
        [TestMethod]
        public void Paging_PageSizeExcess()
        {
            Paging<int> paging = new(Enumerable.Range(0, 10), 15, 1);

            Assert.AreEqual(10, paging.TotalItems);

            Assert.AreEqual(1, paging.TotalPages);

            Assert.IsFalse(paging.HasPreviousPage);

            Assert.IsFalse(paging.HasNextPage);

            Assert.AreEqual(1, paging.CurrentPage);

            CollectionAssert.AreEqual(Enumerable.Range(0, 10).ToList(), paging.CurrentItems.ToList());
        }

        /// <summary>
        /// An empty collection is fine and should result in safe default values
        /// </summary>
        [TestMethod]
        public void Paging_EmptyCollection()
        {
            Paging<int> paging = new(Enumerable.Range(0, 0), 5, 1);

            Assert.IsFalse(paging.HasItems);

            Assert.AreEqual(0, paging.TotalItems);

            Assert.IsEmpty(paging.CurrentItems);

            Assert.IsFalse(paging.HasNextPage);

            Assert.IsFalse(paging.HasPreviousPage);

            Assert.AreEqual(0, paging.CurrentPage);

            Assert.AreEqual(0, paging.TotalPages);
        }

        /// <summary>
        /// Should work equally well with any type including strings
        /// </summary>
        [TestMethod]
        public void Paging_StringCollectionPage2()
        {
            string[] fruit = ["apple", "banana", "orange", "lemon", "apricot", "grapes", "strawberry", "raspberry", "mango"];

            var paging = new Paging<string>(fruit, 3, 2);

            Assert.IsTrue(paging.HasItems);

            Assert.AreEqual(9, paging.TotalItems);

            Assert.HasCount(3, paging.CurrentItems);

            Assert.IsTrue(paging.HasNextPage);

            Assert.IsTrue(paging.HasPreviousPage);

            Assert.AreEqual(2, paging.CurrentPage);

            Assert.AreEqual(3, paging.TotalPages);

            CollectionAssert.AreEqual(new List<string> { "lemon", "apricot", "grapes" }, paging.CurrentItems.ToList());
        }

        /// <summary>
        /// If the current page index is out of bounds should revert to safe defaults
        /// </summary>
        [TestMethod]
        [DataRow(-1, 1)]
        [DataRow(0, 1)]
        [DataRow(1, 1)]
        [DataRow(3, 3)]
        [DataRow(100, 3)]
        public void Paging_CurrentPageIndex(int currentPage, int expectedPage)
        {
            Paging<int> paging = new(Enumerable.Range(0, 9), 3, currentPage);

            Assert.AreEqual(expectedPage, paging.CurrentPage);
        }

        /// <summary>
        /// When you explicitly set the total size of the elements being paginated
        /// </summary>
        [TestMethod]
        [DataRow(1000)]
        public void Paging_SetTotalSize(long totalSize)
        {
            Paging<int> paging = new(Enumerable.Range(0, 100), pageSize: 10, currentPage: 1, totalSize: totalSize);

            Assert.AreEqual(1000, paging.TotalItems);

            Assert.AreEqual(1, paging.CurrentPage);

            Assert.AreEqual(10, paging.PageSize);
        }

        [TestMethod]
        public void ToPagedListTest()
        {
            var numbers = Enumerable.Range(0, 100);

            var paging = numbers.ToPagedList(10, 1);

            Assert.AreEqual(10, paging.PageSize);

            Assert.AreEqual(1, paging.CurrentPage);

            Assert.HasCount(10, paging.CurrentItems);
        }

    }
}