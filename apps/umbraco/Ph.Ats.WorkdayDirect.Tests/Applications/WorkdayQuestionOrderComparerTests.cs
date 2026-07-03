using Ph.Ats.WorkdayDirect.EasyApply;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    [TestClass]
    public sealed class WorkdayQuestionOrderComparerTests
    {
        [TestMethod]
        public void Sort_OrdersTopLevelAlphabeticTokens()
        {
            // Mirrors the real custom questionnaire RaaS report where questions arrive out of order (j, a, c).
            var input = new[] { "j", "a", "c" };

            var sorted = input.OrderBy(x => x, WorkdayQuestionOrderComparer.Instance).ToArray();

            CollectionAssert.AreEqual(new[] { "a", "c", "j" }, sorted);
        }

        [TestMethod]
        public void Sort_PlacesDottedChildAfterParentAndBeforeNextTopLevel()
        {
            // Mirrors the Get_Questionnaires_Request sample: a, b, b.a, c.
            var input = new[] { "c", "b.a", "a", "b" };

            var sorted = input.OrderBy(x => x, WorkdayQuestionOrderComparer.Instance).ToArray();

            CollectionAssert.AreEqual(new[] { "a", "b", "b.a", "c" }, sorted);
        }

        [TestMethod]
        public void Sort_TreatsMultiLetterTokensAsSpreadsheetColumns()
        {
            // Once a questionnaire exceeds 26 questions Workday continues with aa, ab...
            // which must sort after z, not before b (as a plain ordinal compare would do).
            var input = new[] { "aa", "z", "b", "ab" };

            var sorted = input.OrderBy(x => x, WorkdayQuestionOrderComparer.Instance).ToArray();

            CollectionAssert.AreEqual(new[] { "b", "z", "aa", "ab" }, sorted);
        }

        [TestMethod]
        public void Sort_PlacesMissingOrMalformedValuesLast()
        {
            var input = new[] { "b", null, "a", "", "  " };

            var sorted = input.OrderBy(x => x, WorkdayQuestionOrderComparer.Instance).ToArray();

            // The two real values come first, in order; the three empty values keep their relative order after them.
            Assert.AreEqual("a", sorted[0]);
            Assert.AreEqual("b", sorted[1]);
            Assert.IsTrue(string.IsNullOrWhiteSpace(sorted[2]));
            Assert.IsTrue(string.IsNullOrWhiteSpace(sorted[3]));
            Assert.IsTrue(string.IsNullOrWhiteSpace(sorted[4]));
        }

        [TestMethod]
        public void Sort_IsCaseInsensitiveWithinSegment()
        {
            var input = new[] { "B", "a", "A", "b" };

            var sorted = input.OrderBy(x => x, WorkdayQuestionOrderComparer.Instance).ToArray();

            // A/a compare equal and b/B compare equal, so the stable sort preserves their input order.
            CollectionAssert.AreEqual(new[] { "a", "A", "B", "b" }, sorted);
        }
    }
}
