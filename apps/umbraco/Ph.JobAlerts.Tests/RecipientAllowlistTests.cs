using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the matcher used by the staging "only email me" guard. The risk of getting this wrong cuts both ways:
    /// a bug that over-matches will leak emails to real subscribers from a staging environment; a bug that
    /// under-matches will silently skip your own test address and make you think the cycle is broken.
    /// </summary>
    [TestClass]
    public class RecipientAllowlistTests
    {
        // ---- Empty/null allowlist = everyone allowed (production default) ----

        [TestMethod]
        public void Allows_NullAllowlist_ReturnsTrue()
        {
            Assert.IsTrue(RecipientAllowlist.Allows("anyone@example.com", null));
        }

        [TestMethod]
        public void Allows_EmptyAllowlist_ReturnsTrue()
        {
            Assert.IsTrue(RecipientAllowlist.Allows("anyone@example.com", []));
        }

        [TestMethod]
        public void Allows_AllowlistWithOnlyWhitespaceEntries_ReturnsFalse()
        {
            // A configured-but-blank allowlist ("RecipientAllowlist": [""]) should NOT default to permissive —
            // that would be a footgun where an operator intends to lock things down but mistypes the value.
            Assert.IsFalse(RecipientAllowlist.Allows("anyone@example.com", new[] { "", "  " }));
        }

        // ---- Bad input ----

        [TestMethod]
        public void Allows_NullEmail_ReturnsFalse()
        {
            Assert.IsFalse(RecipientAllowlist.Allows(null, new[] { "*@example.com" }));
        }

        [TestMethod]
        public void Allows_WhitespaceEmail_ReturnsFalse()
        {
            Assert.IsFalse(RecipientAllowlist.Allows("   ", new[] { "*@example.com" }));
        }

        // ---- Wildcard domain matching ----

        [TestMethod]
        [DataRow("alice@happydance.love")]
        [DataRow("bob@happydance.love")]
        [DataRow("test+something@happydance.love")]
        [DataRow("ALICE@HAPPYDANCE.LOVE")]  // case-insensitive
        public void Allows_WildcardDomain_MatchesAddressesInThatDomain(string email)
        {
            Assert.IsTrue(RecipientAllowlist.Allows(email, new[] { "*@happydance.love" }));
        }

        [TestMethod]
        [DataRow("alice@example.com")]
        [DataRow("alice@happydance.love.uk")] // close but not the same domain
        [DataRow("happydance.love")]          // no @, not a valid match
        public void Allows_WildcardDomain_RejectsOtherDomains(string email)
        {
            Assert.IsFalse(RecipientAllowlist.Allows(email, new[] { "*@happydance.love" }));
        }

        // ---- Exact address matching ----

        [TestMethod]
        public void Allows_ExactAddress_Matches()
        {
            Assert.IsTrue(RecipientAllowlist.Allows("dan.booth@happydance.love", new[] { "dan.booth@happydance.love" }));
        }

        [TestMethod]
        public void Allows_ExactAddress_IsCaseInsensitive()
        {
            Assert.IsTrue(RecipientAllowlist.Allows("Dan.Booth@Happydance.Love", new[] { "dan.booth@happydance.love" }));
        }

        [TestMethod]
        public void Allows_ExactAddress_RejectsClose()
        {
            // Whole-string match — partial overlap shouldn't count.
            Assert.IsFalse(RecipientAllowlist.Allows("alice@happydance.love", new[] { "dan.booth@happydance.love" }));
            Assert.IsFalse(RecipientAllowlist.Allows("dan.booth@happydance.love.uk", new[] { "dan.booth@happydance.love" }));
        }

        // ---- Combinations ----

        [TestMethod]
        public void Allows_MultiplePatterns_MatchesAnyOne()
        {
            var patterns = new[] { "*@happydance.love", "specific.tester@example.com" };

            Assert.IsTrue(RecipientAllowlist.Allows("alice@happydance.love", patterns));
            Assert.IsTrue(RecipientAllowlist.Allows("specific.tester@example.com", patterns));
            Assert.IsFalse(RecipientAllowlist.Allows("random@example.com", patterns));
        }

        [TestMethod]
        public void Allows_TrimsWhitespaceAroundPatternsAndEmail()
        {
            // Operators editing appsettings.json sometimes leave stray spaces in array entries — don't punish them.
            Assert.IsTrue(RecipientAllowlist.Allows("  alice@happydance.love  ", new[] { "  *@happydance.love  " }));
        }
    }
}
