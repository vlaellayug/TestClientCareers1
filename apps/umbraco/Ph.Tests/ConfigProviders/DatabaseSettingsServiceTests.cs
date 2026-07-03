using Ph.ConfigProviders.Services;

namespace Ph.Tests.ConfigProviders
{
    [TestClass]
    public class DatabaseSettingsServiceTests
    {
        [TestMethod]
        public void TryParseImportEntries_FlattensNestedLeafValues()
        {
            const string json = """
{
  "PhCreative": {
    "CSP": {
      "Foo": "bar",
      "Enabled": true,
      "Version": 3
    }
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, out var entries, out var errors, out bool repairedJson);

            Assert.IsTrue(success);
            Assert.IsFalse(repairedJson);
            Assert.IsEmpty(errors);
            Assert.HasCount(3, entries);
            Assert.AreEqual("PhCreative:CSP:Foo", entries[0].Key);
            Assert.AreEqual("bar", entries[0].Value);
            Assert.AreEqual("PhCreative:CSP:Enabled", entries[1].Key);
            Assert.AreEqual("true", entries[1].Value);
            Assert.AreEqual("PhCreative:CSP:Version", entries[2].Key);
            Assert.AreEqual("3", entries[2].Value);
        }

        [TestMethod]
        public void TryParseImportEntries_RepairsMissingTrailingBraces()
        {
            const string json = """
{
  "PhCreative": {
    "CSP": {
      "Foo": "bar"
    }
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, out var entries, out var errors, out bool repairedJson);

            Assert.IsTrue(success);
            Assert.IsTrue(repairedJson);
            Assert.IsEmpty(errors);
            Assert.HasCount(1, entries);
            Assert.AreEqual("PhCreative:CSP:Foo", entries[0].Key);
        }

        [TestMethod]
        public void TryParseImportEntries_AcceptsTopLevelPropertyFragment()
        {
            const string json = """
"SuccessFactors": {
  "ApiKeyAuth": {
    "ApiKey": "PkqQXnvFRNQFitpAqKbzLS0f4OxlaRuV"
  },
  "OAuth": {
    "ClientId": "MmZlNTM0MjIzODIwZjU0MWI0ODg4MTZiYmUzNA",
    "CertificatePassword": "happywarb"
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, out var entries, out var errors, out bool _);

            Assert.IsTrue(success);
            Assert.IsEmpty(errors);
            Assert.HasCount(3, entries);
            Assert.AreEqual("SuccessFactors:ApiKeyAuth:ApiKey", entries[0].Key);
            Assert.AreEqual("SuccessFactors:OAuth:ClientId", entries[1].Key);
            Assert.AreEqual("SuccessFactors:OAuth:CertificatePassword", entries[2].Key);
        }

        [TestMethod]
        public void TryParseImportEntries_RejectsArrays()
        {
            const string json = """
{
  "PhCreative": {
    "CSP": {
      "AllowedOrigins": ["a", "b"]
    }
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, out var entries, out var errors, out _);

            Assert.IsFalse(success);
            Assert.IsEmpty(entries);
            Assert.HasCount(1, errors);
            Assert.Contains("Arrays are not supported", errors[0]);
        }

        [TestMethod]
        public void TryParseImportEntries_RejectsNullValues()
        {
            const string json = """
{
  "PhCreative": {
    "CSP": {
      "Foo": null
    }
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, out var entries, out var errors, out _);

            Assert.IsFalse(success);
            Assert.IsEmpty(entries);
            Assert.HasCount(1, errors);
            Assert.Contains("Null values are not supported", errors[0]);
        }

        [TestMethod]
        public void TryParseImportEntries_WrapsInPhCreative_WhenEnabledAndRootMissing()
        {
            const string json = """
{
  "Icims": {
    "OAuth": {
      "ClientId": "abc",
      "ClientSecret": "shhh"
    }
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, wrapInPhCreative: true, out var entries, out var errors, out _, out bool wrapped);

            Assert.IsTrue(success);
            Assert.IsEmpty(errors);
            Assert.IsTrue(wrapped);
            Assert.HasCount(2, entries);
            Assert.AreEqual("PhCreative:Icims:OAuth:ClientId", entries[0].Key);
            Assert.AreEqual("PhCreative:Icims:OAuth:ClientSecret", entries[1].Key);
        }

        [TestMethod]
        public void TryParseImportEntries_DoesNotDoubleWrap_WhenRootAlreadyPhCreative()
        {
            const string json = """
{
  "PhCreative": {
    "Icims": {
      "OAuth": {
        "ClientId": "abc"
      }
    }
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, wrapInPhCreative: true, out var entries, out var errors, out _, out bool wrapped);

            Assert.IsTrue(success);
            Assert.IsEmpty(errors);
            Assert.IsFalse(wrapped);
            Assert.HasCount(1, entries);
            Assert.AreEqual("PhCreative:Icims:OAuth:ClientId", entries[0].Key);
        }

        [TestMethod]
        public void TryParseImportEntries_FragmentWithWrap_ProducesExpectedKeys()
        {
            const string json = """
"Icims": {
  "OAuth": {
    "ClientId": "abc"
  }
}
""";

            bool success = DatabaseSettingsService.TryParseImportEntries(json, wrapInPhCreative: true, out var entries, out var errors, out _, out bool wrapped);

            Assert.IsTrue(success);
            Assert.IsEmpty(errors);
            Assert.IsTrue(wrapped);
            Assert.HasCount(1, entries);
            Assert.AreEqual("PhCreative:Icims:OAuth:ClientId", entries[0].Key);
        }

        [TestMethod]
        public void MaskValueForPreview_ShortValuesAreFullyMasked()
        {
            Assert.AreEqual("••••", DatabaseSettingsService.MaskValueForPreview("abcd"));
            Assert.AreEqual("•", DatabaseSettingsService.MaskValueForPreview("a"));
            Assert.AreEqual(string.Empty, DatabaseSettingsService.MaskValueForPreview(string.Empty));
        }

        [TestMethod]
        public void MaskValueForPreview_LongerValuesShowEdges()
        {
            string masked = DatabaseSettingsService.MaskValueForPreview("abcdefghij");
            Assert.AreEqual("ab…ij", masked);
        }

        [TestMethod]
        public void TryRepairIncompleteJson_RejectsMismatchedClosers()
        {
            const string json = """
{
  "PhCreative": ]
}
""";

            bool success = DatabaseSettingsService.TryRepairIncompleteJson(json, out _, out bool changed, out string? error);

            Assert.IsFalse(success);
            Assert.IsFalse(changed);
            Assert.IsNotNull(error);
            Assert.Contains("mismatched closing braces or brackets", error);
        }
    }
}
