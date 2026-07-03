using FluentAssertions;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.Services;

namespace Ph.Ats.Icims.Tests.Applications
{
    /// <summary>
    /// Tests for <c>IcimsJobConditionEvaluator</c>. Pure logic — no mocks needed. Locks down
    /// the operator vocabulary and the always-active fallback behaviour so the form builder's
    /// section visibility stays in lock-step with the submission mapper's drop-tampered-fields
    /// guard.
    /// </summary>
    [TestClass]
    public sealed class IcimsJobConditionEvaluatorTests
    {
        // -------- Predicate operators -------------------------------------------

        [TestMethod]
        public void Equals_MatchesCaseInsensitively()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "equals", Value = "US" } },
                Dict(("country", "us")));

            matched.Should().BeTrue();
        }

        [TestMethod]
        public void Equals_RejectsDifferentValue()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "equals", Value = "US" } },
                Dict(("country", "GB")));

            matched.Should().BeFalse();
        }

        [TestMethod]
        public void NotEquals_PassesWhenValueDiffers()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "notEquals", Value = "US" } },
                Dict(("country", "GB")));

            matched.Should().BeTrue();
        }

        [TestMethod]
        public void In_MatchesAnyOfValues()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[]
                {
                    new IcimsJobMetadataPredicate
                    {
                        Attribute = "employeeClassId",
                        Operator = "in",
                        Values = new List<string> { "C28336", "C28338" }
                    }
                },
                Dict(("employeeClassId", "C28338")));

            matched.Should().BeTrue();
        }

        [TestMethod]
        public void NotIn_RejectsListedValue()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[]
                {
                    new IcimsJobMetadataPredicate
                    {
                        Attribute = "employeeClassId",
                        Operator = "notIn",
                        Values = new List<string> { "C28336", "C28338" }
                    }
                },
                Dict(("employeeClassId", "C28336")));

            matched.Should().BeFalse();
        }

        [TestMethod]
        public void HasValue_PassesWhenAttributePresent()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "hasValue" } },
                Dict(("country", "GB")));

            matched.Should().BeTrue();
        }

        [TestMethod]
        public void HasValue_FailsWhenAttributeMissing()
        {
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "hasValue" } },
                Dict());

            matched.Should().BeFalse();
        }

        [TestMethod]
        public void UnknownOperator_FailsClosed()
        {
            // Defence-in-depth — an unknown operator must not accidentally pass.
            var matched = IcimsJobConditionEvaluator.Matches(
                new[] { new IcimsJobMetadataPredicate { Attribute = "country", Operator = "regex", Value = "^US$" } },
                Dict(("country", "US")));

            matched.Should().BeFalse();
        }

        // -------- Multi-predicate AND -------------------------------------------

        [TestMethod]
        public void MultiplePredicates_AreAnded()
        {
            // Brazil intern rule: country = BR AND employeeClassId ∈ {C28336, C28338}.
            var predicates = new[]
            {
                new IcimsJobMetadataPredicate { Attribute = "country", Operator = "equals", Value = "BR" },
                new IcimsJobMetadataPredicate
                {
                    Attribute = "employeeClassId",
                    Operator = "in",
                    Values = new List<string> { "C28336", "C28338" }
                }
            };

            IcimsJobConditionEvaluator.Matches(predicates, Dict(("country", "BR"), ("employeeClassId", "C28336"))).Should().BeTrue();
            IcimsJobConditionEvaluator.Matches(predicates, Dict(("country", "BR"), ("employeeClassId", "C28999"))).Should().BeFalse();
            IcimsJobConditionEvaluator.Matches(predicates, Dict(("country", "MX"), ("employeeClassId", "C28336"))).Should().BeFalse();
        }

        [TestMethod]
        public void EmptyPredicateList_AlwaysMatches()
        {
            IcimsJobConditionEvaluator.Matches(Array.Empty<IcimsJobMetadataPredicate>(), Dict()).Should().BeTrue();
        }

        // -------- Active-field-id resolution ------------------------------------

        [TestMethod]
        public void ResolveActiveFieldIds_IncludesUnconditionalFields()
        {
            var extras = new IcimsExtraFieldsConfig
            {
                Sections = new List<IcimsSectionDefinition>
                {
                    new()
                    {
                        Section = "candidate",
                        Fields = new List<IcimsExtraFieldDefinition>
                        {
                            new() { FieldId = "firstName", IcimsField = "firstname" },
                            new() { FieldId = "lastName", IcimsField = "lastname" }
                        }
                    }
                }
            };

            var active = IcimsJobConditionEvaluator.ResolveActiveFieldIds(extras, Dict());

            active.Should().BeEquivalentTo(new[] { "firstName", "lastName" });
        }

        [TestMethod]
        public void ResolveActiveFieldIds_AddsConditionalFieldsWhenMatch()
        {
            var extras = new IcimsExtraFieldsConfig
            {
                Sections = new List<IcimsSectionDefinition>
                {
                    new()
                    {
                        Section = "candidate",
                        Fields = new List<IcimsExtraFieldDefinition>
                        {
                            new() { FieldId = "firstName", IcimsField = "firstname" }
                        }
                    },
                    new()
                    {
                        Section = "usVisa",
                        Match = new List<IcimsJobMetadataPredicate>
                        {
                            new() { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                        },
                        Fields = new List<IcimsExtraFieldDefinition>
                        {
                            new() { FieldId = "usSponsorship", IcimsField = "field29489" }
                        }
                    }
                }
            };

            IcimsJobConditionEvaluator.ResolveActiveFieldIds(extras, Dict(("primaryCountryCode", "US")))
                .Should().BeEquivalentTo(new[] { "firstName", "usSponsorship" });
        }

        [TestMethod]
        public void ResolveActiveFieldIds_ExcludesConditionalFieldsWhenNoMatch()
        {
            var extras = new IcimsExtraFieldsConfig
            {
                Sections = new List<IcimsSectionDefinition>
                {
                    new()
                    {
                        Section = "candidate",
                        Fields = new List<IcimsExtraFieldDefinition>
                        {
                            new() { FieldId = "firstName", IcimsField = "firstname" }
                        }
                    },
                    new()
                    {
                        Section = "usVisa",
                        Match = new List<IcimsJobMetadataPredicate>
                        {
                            new() { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                        },
                        Fields = new List<IcimsExtraFieldDefinition>
                        {
                            new() { FieldId = "usSponsorship", IcimsField = "field29489" }
                        }
                    }
                }
            };

            IcimsJobConditionEvaluator.ResolveActiveFieldIds(extras, Dict(("primaryCountryCode", "GB")))
                .Should().BeEquivalentTo(new[] { "firstName" });
        }

        private static Dictionary<string, string?> Dict(params (string Key, string? Value)[] entries)
        {
            var d = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (k, v) in entries)
            {
                d[k] = v;
            }
            return d;
        }
    }
}
