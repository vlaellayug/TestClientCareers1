using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass()]
    public class IEnumerableTests
    {
        [TestMethod]
        [DataRow("dan@happydance.love", new string[] { "cheese.com", "banana.com", "happydance.love", "carrots.co.uk" })]
        [DataRow("dan@happydance.love", new string[] { "silly.com", "tuna.com", "smellybum.co.uk", "happydance.love" })]
        public void TextDoes_EndsWithAny(string text, IEnumerable<string> endings)
        {
            bool match = text.EndsWithAny(endings);
            Assert.IsTrue(match);
        }

        [TestMethod]
        [DataRow("dan@HappyDance.love", new string[] { "Cheese.com", "Banana.Com", "happydance.Love", "Carrots.co.uk" })]
        public void TextDoes_EndsWithAny_CaseInsensitive(string text, IEnumerable<string> endings)
        {
            bool match = text.EndsWithAny(endings, StringComparison.OrdinalIgnoreCase);
            Assert.IsTrue(match);
        }

        [TestMethod]
        [DataRow("dan@happydance.fish", new string[] { "cheese.com", "banana.com", "happydance.love", "carrots.co.uk" })]
        public void TextDoesNot_EndsWithAny(string text, IEnumerable<string> endings)
        {
            bool match = text.EndsWithAny(endings);

            Assert.IsFalse(match);
        }

        [TestMethod]
        [DataRow("dan@happydance.love", new string[] { "karen@", "harry@", "dan@", "@paul" })]
        public void TextDoes_StartWithAny(string text, IEnumerable<string> starts)
        {
            bool match = text.StartsWithAny(starts);
            Assert.IsTrue(match);
        }

    }
}
