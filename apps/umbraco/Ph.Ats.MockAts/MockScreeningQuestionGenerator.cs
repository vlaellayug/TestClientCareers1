using System.Text.Json;
using Ph.Ats.MockAts.Models;

namespace Ph.Ats.MockAts
{
    /// <summary>
    /// Builds <see cref="MockScreeningQuestionSet"/> JSON for a fake vacancy. Demo jobs use deterministic
    /// fixed sets keyed by <see cref="DemoKeys"/>; random jobs draw from a small template catalogue using
    /// the seeded <see cref="Random"/> threaded through the existing vacancy generator.
    /// </summary>
    public static class MockScreeningQuestionGenerator
    {
        /// <summary>Deterministic permutation keys for demo jobs.</summary>
        public static class DemoKeys
        {
            public const string None = "none";
            public const string TextOnly = "text-only";
            public const string Selects = "selects";
            public const string Consent = "consent";
            public const string AllTypes = "all-types";
            public const string Engineering = "engineering";
            public const string CustomerSupport = "customer-support";
            public const string Healthcare = "healthcare";
            public const string Retail = "retail";
            public const string Leadership = "leadership";
        }

        private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

        /// <summary>
        /// Returns a deterministic JSON payload for a given demo key. The same key always yields the same payload.
        /// Returning null indicates "this job has no screening questions".
        /// </summary>
        public static string? GenerateForDemo(string demoKey)
        {
            var set = demoKey switch
            {
                DemoKeys.None => null,
                DemoKeys.TextOnly => BuildTextOnlySet(),
                DemoKeys.Selects => BuildSelectsSet(),
                DemoKeys.Consent => BuildConsentSet(),
                DemoKeys.AllTypes => BuildAllTypesSet(),
                DemoKeys.Engineering => BuildEngineeringSet(),
                DemoKeys.CustomerSupport => BuildCustomerSupportSet(),
                DemoKeys.Healthcare => BuildHealthcareSet(),
                DemoKeys.Retail => BuildRetailSet(),
                DemoKeys.Leadership => BuildLeadershipSet(),
                _ => null
            };

            return set == null ? null : JsonSerializer.Serialize(set, SerializerOptions);
        }

        /// <summary>
        /// Returns a randomised but coherent JSON payload, or null to simulate "no screening questions".
        /// Determinism comes from the caller's seeded <see cref="Random"/>.
        /// </summary>
        public static string? GenerateRandom(Random rnd)
        {
            // ~25% of jobs have no screening questions
            if (rnd.Next(0, 4) == 0)
            {
                return null;
            }

            var pool = new List<MockScreeningQuestion>
            {
                MakeText("yearsExperience", "How many years of relevant experience do you have?", required: true, maxLength: 4),
                MakeText("noticePeriod", "What is your notice period?", required: false, maxLength: 50),
                MakeTextarea("whyInterested", "Why are you interested in this role?", required: true, maxLength: 750),
                MakeSingleSelect("eligibleToWork", "Are you eligible to work in the country of this role?", required: true,
                    Option("yes", "Yes"), Option("no", "No")),
                MakeSingleSelect("workArrangement", "Preferred work arrangement?", required: false,
                    Option("onSite", "On-site"), Option("hybrid", "Hybrid"), Option("remote", "Remote")),
                MakeMultiSelect("availableDays", "Which days are you available?", required: false,
                    Option("mon", "Monday"), Option("tue", "Tuesday"), Option("wed", "Wednesday"),
                    Option("thu", "Thursday"), Option("fri", "Friday")),
                MakeCheckbox("contactConsent", "I consent to being contacted about this role.", required: true)
            };

            var count = rnd.Next(1, Math.Min(5, pool.Count) + 1);
            var picked = new List<MockScreeningQuestion>(count);

            for (var i = 0; i < count; i++)
            {
                var idx = rnd.Next(pool.Count);
                var q = pool[idx];
                pool.RemoveAt(idx);
                q.Order = i;
                picked.Add(q);
            }

            var set = new MockScreeningQuestionSet
            {
                SetKey = "screening",
                Questions = picked
            };

            return JsonSerializer.Serialize(set, SerializerOptions);
        }

        private static MockScreeningQuestionSet BuildTextOnlySet() => new()
        {
            SetKey = "screening",
            Questions =
            [
                MakeText("yearsExperience", "How many years of relevant experience do you have?", required: true, order: 0, maxLength: 4),
                MakeTextarea("whyInterested", "Why are you interested in this position?", required: true, order: 1, maxLength: 750),
                MakeSingleSelect("workArrangement", "Preferred work arrangement?", required: true, order: 2,
                    Option("onSite", "On-site"), Option("hybrid", "Hybrid"), Option("remote", "Remote")),
                MakeMultiSelect("availableDays", "Which days are you available?", required: false, order: 3,
                    Option("mon", "Monday"), Option("tue", "Tuesday"), Option("wed", "Wednesday"),
                    Option("thu", "Thursday"), Option("fri", "Friday")),
                MakeCheckbox("contactConsent", "I consent to being contacted about this role.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestionSet BuildSelectsSet() => new()
        {
            SetKey = "screening",
            Questions =
            [
                MakeSingleSelect("eligibleToWork", "Are you eligible to work in the country of this role?", required: true, order: 0,
                    Option("yes", "Yes"), Option("no", "No")),
                MakeMultiSelect("languages", "Which languages are you fluent in?", required: false, order: 1,
                    Option("en", "English"), Option("es", "Spanish"), Option("fr", "French"), Option("de", "German")),
                MakeText("noticePeriod", "What is your notice period?", required: true, order: 2, maxLength: 50),
                MakeTextarea("accessibilityNeeds", "Tell us about any adjustments you may need during interview.", required: false, order: 3, maxLength: 1000),
                MakeCheckbox("privacyConsent", "I confirm I have read the privacy notice.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestionSet BuildConsentSet() => new()
        {
            SetKey = "screening",
            Questions =
            [
                MakeCheckbox("contactConsent", "I consent to being contacted about this role.", required: true, order: 0),
                MakeText("preferredName", "Preferred name", required: false, order: 1, maxLength: 100),
                MakeTextarea("coverNote", "Add a short note for the hiring team.", required: false, order: 2, maxLength: 500),
                MakeSingleSelect("relocation", "Would you consider relocating?", required: true, order: 3,
                    Option("yes", "Yes"), Option("no", "No"), Option("depends", "It depends")),
                MakeMultiSelect("communicationPreferences", "How would you like us to contact you?", required: false, order: 4,
                    Option("email", "Email"), Option("phone", "Phone"), Option("sms", "SMS"))
            ]
        };

        private static MockScreeningQuestionSet BuildAllTypesSet() => new()
        {
            SetKey = "screening",
            Questions =
            [
                MakeText("yearsExperience", "How many years of relevant experience do you have?", required: true, order: 0),
                MakeTextarea("whyInterested", "Why are you interested in this position?", required: true, order: 1),
                MakeSingleSelect("workArrangement", "Preferred work arrangement?", required: false, order: 2,
                    Option("onSite", "On-site"), Option("hybrid", "Hybrid"), Option("remote", "Remote")),
                MakeMultiSelect("availableDays", "Which days are you available?", required: false, order: 3,
                    Option("mon", "Monday"), Option("tue", "Tuesday"), Option("wed", "Wednesday"),
                    Option("thu", "Thursday"), Option("fri", "Friday")),
                MakeCheckbox("contactConsent", "I consent to being contacted about this role.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestionSet BuildEngineeringSet() => new()
        {
            SetKey = "engineering-screening",
            RequiresCoverLetter = true,
            Questions =
            [
                Configure(MakeText("githubProfile", "GitHub, portfolio, or project link", required: false, order: 0, maxLength: 250),
                    q =>
                    {
                        q.Placeholder = "https://github.com/example";
                        q.HelpText = "Use 'fail' to exercise the mock API validation error.";
                        q.ApiValidation = true;
                    }),
                Configure(MakeTextarea("technicalChallenge", "Describe a technical problem you solved recently.", required: true, order: 1, maxLength: 1000),
                    q =>
                    {
                        q.HelpText = "A few concise paragraphs is enough.";
                        q.ValidationMessage = "Tell us about one recent technical problem.";
                    }),
                MakeSingleSelect("workArrangement", "Preferred work arrangement?", required: true, order: 2,
                    Option("onSite", "On-site"), Option("hybrid", "Hybrid"), Option("remote", "Remote")),
                MakeMultiSelect("stackExperience", "Which technologies have you used professionally?", required: true, order: 3,
                    Option("dotnet", ".NET"), Option("react", "React"), Option("azure", "Azure"), Option("sql", "SQL")),
                Configure(MakeCheckbox("openSourceConsent", "I consent to the team reviewing the public work I linked above.", required: false, order: 4),
                    q => q.VisibleWhenFieldId = "githubProfile")
            ]
        };

        private static MockScreeningQuestionSet BuildCustomerSupportSet() => new()
        {
            SetKey = "support-screening",
            Questions =
            [
                Configure(MakeText("noticePeriod", "What is your notice period?", required: true, order: 0, maxLength: 50),
                    q => q.DefaultValue = "Immediately available"),
                MakeTextarea("customerScenario", "How would you calm a frustrated customer?", required: true, order: 1, maxLength: 900),
                MakeSingleSelect("shiftPattern", "Which shift pattern can you work?", required: true, order: 2,
                    Option("weekdays", "Weekdays"), Option("evenings", "Evenings"), Option("weekends", "Weekends")),
                MakeMultiSelect("supportChannels", "Which support channels have you used?", required: true, order: 3,
                    Option("phone", "Phone"), Option("email", "Email"), Option("chat", "Live chat"), Option("social", "Social media")),
                Configure(MakeCheckbox("weekendConsent", "I understand this role may include weekend cover.", required: true, order: 4),
                    q =>
                    {
                        q.VisibleWhenFieldId = "shiftPattern";
                        q.VisibleWhenValue = "weekends";
                    })
            ]
        };

        private static MockScreeningQuestionSet BuildHealthcareSet() => new()
        {
            SetKey = "healthcare-screening",
            RequiresCoverLetter = true,
            Questions =
            [
                Configure(MakeText("certificationNumber", "Certification or licence number", required: true, order: 0, maxLength: 80),
                    q =>
                    {
                        q.ApiValidation = true;
                        q.ValidationMessage = "Provide your current certification or licence number.";
                    }),
                MakeTextarea("patientCareExample", "Share an example of excellent patient care.", required: true, order: 1, maxLength: 1000),
                MakeSingleSelect("cprCertification", "Do you hold current CPR/BLS certification?", required: true, order: 2,
                    Option("yes", "Yes"), Option("inProgress", "In progress"), Option("no", "No")),
                MakeMultiSelect("clinicalSystems", "Which clinical systems have you used?", required: false, order: 3,
                    Option("epic", "Epic"), Option("cerner", "Cerner"), Option("emis", "EMIS"), Option("other", "Other")),
                MakeCheckbox("backgroundCheckConsent", "I consent to role-related background checks.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestionSet BuildRetailSet() => new()
        {
            SetKey = "retail-screening",
            Questions =
            [
                MakeText("storeVolume", "Largest store team size you have managed", required: false, order: 0, maxLength: 20),
                MakeTextarea("salesImprovement", "Tell us about a sales improvement you led.", required: true, order: 1, maxLength: 900),
                MakeSingleSelect("travelAvailability", "Can you travel between store locations?", required: true, order: 2,
                    Option("yes", "Yes"), Option("occasionally", "Occasionally"), Option("no", "No")),
                MakeMultiSelect("retailSkills", "Which areas are you strongest in?", required: true, order: 3,
                    Option("merchandising", "Merchandising"), Option("inventory", "Inventory"), Option("coaching", "Coaching"), Option("lossPrevention", "Loss prevention")),
                MakeCheckbox("holidayConsent", "I can work peak seasonal trading periods.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestionSet BuildLeadershipSet() => new()
        {
            SetKey = "leadership-screening",
            RequiresCoverLetter = true,
            Questions =
            [
                MakeText("teamSize", "Largest team you have led", required: true, order: 0, maxLength: 20),
                Configure(MakeTextarea("leadershipApproach", "Describe your leadership approach.", required: true, order: 1, maxLength: 1200),
                    q => q.DescriptionHtml = "<p>Please include how you coach, delegate, and measure outcomes.</p>"),
                MakeSingleSelect("strategicScope", "What strategic scope have you owned?", required: true, order: 2,
                    Option("department", "Department"), Option("region", "Region"), Option("global", "Global")),
                MakeMultiSelect("leadershipDomains", "Which domains have you led?", required: false, order: 3,
                    Option("people", "People"), Option("finance", "Finance"), Option("operations", "Operations"), Option("technology", "Technology")),
                MakeCheckbox("executiveSearchConsent", "I consent to executive search references being checked.", required: true, order: 4)
            ]
        };

        private static MockScreeningQuestion MakeText(string key, string label, bool required, int order = 0, int? maxLength = null) =>
            new() { Key = key, Type = "text", Label = label, Required = required, Order = order, MaxLength = maxLength };

        private static MockScreeningQuestion MakeTextarea(string key, string label, bool required, int order = 0, int? maxLength = null) =>
            new() { Key = key, Type = "textarea", Label = label, Required = required, Order = order, MaxLength = maxLength };

        private static MockScreeningQuestion MakeSingleSelect(string key, string label, bool required, params MockScreeningOption[] options) =>
            MakeSingleSelect(key, label, required, order: 0, options);

        private static MockScreeningQuestion MakeSingleSelect(string key, string label, bool required, int order, params MockScreeningOption[] options) =>
            new() { Key = key, Type = "singleSelect", Label = label, Required = required, Order = order, Options = [.. options] };

        private static MockScreeningQuestion MakeMultiSelect(string key, string label, bool required, params MockScreeningOption[] options) =>
            MakeMultiSelect(key, label, required, order: 0, options);

        private static MockScreeningQuestion MakeMultiSelect(string key, string label, bool required, int order, params MockScreeningOption[] options) =>
            new() { Key = key, Type = "multiSelect", Label = label, Required = required, Order = order, Options = [.. options] };

        private static MockScreeningQuestion MakeCheckbox(string key, string label, bool required, int order = 0) =>
            new() { Key = key, Type = "checkbox", Label = label, Required = required, Order = order };

        private static MockScreeningQuestion Configure(MockScreeningQuestion question, Action<MockScreeningQuestion> configure)
        {
            configure(question);
            return question;
        }

        private static MockScreeningOption Option(string key, string label) =>
            new() { Key = key, Value = key, Label = label };
    }
}
