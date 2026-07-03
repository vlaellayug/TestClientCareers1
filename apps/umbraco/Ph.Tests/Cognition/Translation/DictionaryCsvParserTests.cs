using System.Text;
using FluentAssertions;
using Ph.Cognition.Translation.Services;

namespace Ph.Tests.Cognition.Translation
{
    /// <summary>
    /// Tests the <see cref="DictionaryCsvParser"/> CSV parsing and normalisation helpers.
    /// </summary>
    [TestClass]
    public class DictionaryCsvParserTests
    {
        private static Stream ToStream(string content)
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(content));
        }

        private static DictionaryCsvParser.ParseResult Parse(string content)
        {
            return new DictionaryCsvParser().Parse(ToStream(content));
        }

        [TestMethod]
        public void Parse_ReadsHeaderCultures_AndRows()
        {
            const string csv = "action,parent_dictionary,item_name,key,en-US,es,pt,notes\r\n" +
                               "ADD,applyForm,Apply Heading,applyHeading,Apply,Aplicar,Candidatar-se,\r\n";

            var result = Parse(csv);

            result.IsValid.Should().BeTrue();
            result.CultureColumns.Should().BeEquivalentTo(new[] { "en-US", "es", "pt" });
            result.Rows.Should().HaveCount(1);

            var row = result.Rows[0];
            row.Action.Should().Be("ADD");
            row.ParentDictionary.Should().Be("applyForm");
            row.ItemName.Should().Be("Apply Heading");
            row.Translations["en-US"].Should().Be("Apply");
            row.Translations["es"].Should().Be("Aplicar");
            row.Translations["pt"].Should().Be("Candidatar-se");
        }

        [TestMethod]
        public void Parse_HandlesQuotedFieldsContainingCommas()
        {
            const string csv = "action,parent_dictionary,item_name,key,en-US,es,pt,notes\r\n" +
                               "ADD,applyForm,Cv Parsed No Match,cvParsedNoMatch,\"Your CV has been parsed, but no fields matched.\",\"Procesado, sin coincidencias.\",\"Processado, sem correspondencias.\",\r\n";

            var result = Parse(csv);

            result.Rows.Should().HaveCount(1);
            result.Rows[0].Translations["en-US"].Should().Be("Your CV has been parsed, but no fields matched.");
            result.Rows[0].Translations["es"].Should().Be("Procesado, sin coincidencias.");
        }

        [TestMethod]
        public void Parse_BlankTranslations_AreStoredAsNull()
        {
            const string csv = "action,parent_dictionary,item_name,key,en-US,es,pt,notes\r\n" +
                               "ADD,conversationalnavigation,,discoverOurBenefits,,,,translation not in import doc\r\n";

            var result = Parse(csv);

            var row = result.Rows[0];
            row.ItemName.Should().BeEmpty();
            row.Translations["en-US"].Should().BeNull();
            row.Translations["es"].Should().BeNull();
            row.Translations["pt"].Should().BeNull();
        }

        [TestMethod]
        public void Parse_EmptyFile_IsInvalid()
        {
            var result = Parse(string.Empty);

            result.IsValid.Should().BeFalse();
            result.ValidationMessage.Should().NotBeNullOrEmpty();
        }

        [TestMethod]
        public void Parse_HeaderWithNoCultureColumns_IsInvalid()
        {
            const string csv = "action,parent_dictionary,item_name,key,notes\r\n";

            var result = Parse(csv);

            result.IsValid.Should().BeFalse();
            result.ValidationMessage.Should().Contain("culture");
        }

        [TestMethod]
        public void Parse_MissingItemNameColumn_IsInvalid()
        {
            const string csv = "action,parent_dictionary,key,en-US,notes\r\n";

            var result = Parse(csv);

            result.IsValid.Should().BeFalse();
            result.ValidationMessage.Should().Contain("item_name");
        }

        [TestMethod]
        public void Parse_NormalisesUnderscoreCultureInHeader()
        {
            const string csv = "action,parent_dictionary,item_name,key,en_us,es\r\n" +
                               "ADD,site,Hello,hello,Hi,Hola\r\n";

            var result = Parse(csv);

            // Underscores become hyphens; casing is preserved (matching against languages is case-insensitive).
            result.CultureColumns.Should().Contain("en-us");
            result.Rows[0].Translations.Should().ContainKey("EN-US");
        }

        [DataTestMethod]
        [DataRow("applyForm", "Apply Form")]
        [DataRow("jobMatch", "Job Match")]
        [DataRow("siteSearch", "Site Search")]
        [DataRow("languageSwitcher", "Language Switcher")]
        [DataRow("conversationalNavigation", "Conversational Navigation")]
        [DataRow("conversationalnavigation", "Conversationalnavigation")]
        [DataRow("site", "Site")]
        [DataRow("", "")]
        public void ExpandParentKey_DeCamelCasesToTitleCase(string input, string expected)
        {
            DictionaryCsvParser.ExpandParentKey(input).Should().Be(expected);
        }

        [DataTestMethod]
        [DataRow("en_us", "en-us")]
        [DataRow("en-US", "en-US")]
        [DataRow(" pt ", "pt")]
        [DataRow("es", "es")]
        public void NormaliseCulture_ReplacesUnderscoreAndTrims(string input, string expected)
        {
            // NormaliseCulture only swaps underscores for hyphens and trims; matching is case-insensitive elsewhere.
            DictionaryCsvParser.NormaliseCulture(input).Should().Be(expected);
        }
    }
}
