using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services;

namespace Ph.JobsBoard.Tests
{
    [TestClass]
    public class JobResultLocalizerTests
    {
        private static JobResultLocalizer CreateLocalizer(MultilingualSearchOptions multilingual, AzureSearchConfig? searchConfig = null)
        {
            return new JobResultLocalizer(
                Options.Create(multilingual),
                Options.Create(searchConfig ?? new AzureSearchConfig()));
        }

        [TestMethod]
        public void Apply_NoOp_WhenMultilingualDisabledAndLegacyOff()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions { Enabled = false });
            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields = [new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Ingeniero Senior" }]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Senior Engineer", job.Title);
        }

        [TestMethod]
        public void Apply_SubstitutesTitle_WhenMultilingualEnabled()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizedDisplayFields = ["Title"]
            });

            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields = [new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Ingeniero Senior" }]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Ingeniero Senior", job.Title);
        }

        [TestMethod]
        public void Apply_LeavesTitle_WhenCultureMatchesDefault()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizedDisplayFields = ["Title"]
            });

            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields = [new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Ingeniero Senior" }]
            };

            localizer.Apply(job, "en-US");

            Assert.AreEqual("Senior Engineer", job.Title);
        }

        [TestMethod]
        public void Apply_LeavesTitle_WhenCultureNotSupported()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["fr"],
                LocalizedDisplayFields = ["Title"]
            });

            var job = new AzureJobResult
            {
                Title = "Senior Engineer",
                LocalizedFields = [new AzureJobLocalizedField { Field = "Title", Culture = "es", Value = "Ingeniero Senior" }]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Senior Engineer", job.Title);
        }

        [TestMethod]
        public void Apply_TeamLocalisation_SubstitutesNameAndSubTeam()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizeTeamDisplay = true
            });

            var job = new AzureJobResult
            {
                Teams =
                [
                    new AzureJobTeam
                    {
                        Name = "Engineering",
                        SubTeam = "Backend",
                        Localizations =
                        [
                            new AzureJobTeamLocalization { Culture = "es", Name = "Ingeniería", SubTeam = "Backend (ES)" }
                        ]
                    }
                ]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Ingeniería", job.Teams[0].Name);
            Assert.AreEqual("Backend (ES)", job.Teams[0].SubTeam);
        }

        [TestMethod]
        public void Apply_TeamLocalisation_NoOp_WhenLocalizeTeamDisplayFalse()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizeTeamDisplay = false
            });

            var job = new AzureJobResult
            {
                Teams =
                [
                    new AzureJobTeam
                    {
                        Name = "Engineering",
                        Localizations = [new AzureJobTeamLocalization { Culture = "es", Name = "Ingeniería" }]
                    }
                ]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Engineering", job.Teams[0].Name);
        }

        [TestMethod]
        public void Apply_LocationLocalisation_SubstitutesCityRegionCountry()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizeLocationDisplay = true
            });

            var job = new AzureJobResult
            {
                Locations =
                [
                    new AzureJobLocation
                    {
                        Identifier = "1",
                        City = "London",
                        Region = "Greater London",
                        Country = "United Kingdom",
                        Localizations =
                        [
                            new AzureJobLocationLocalization { Culture = "es", City = "Londres", Country = "Reino Unido" }
                        ]
                    }
                ]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Londres", job.Locations[0].City);
            Assert.AreEqual("Greater London", job.Locations[0].Region, "null fields preserve canonical value");
            Assert.AreEqual("Reino Unido", job.Locations[0].Country);
        }

        [TestMethod]
        public void Apply_LocationLocalisation_BaseLanguageFallback()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizeLocationDisplay = true
            });

            var job = new AzureJobResult
            {
                Locations =
                [
                    new AzureJobLocation
                    {
                        Identifier = "1",
                        City = "Madrid",
                        Localizations =
                        [
                            new AzureJobLocationLocalization { Culture = "es", City = "Madrid (ES)" }
                        ]
                    }
                ]
            };

            localizer.Apply(job, "es-MX");

            Assert.AreEqual("Madrid (ES)", job.Locations[0].City);
        }

        [TestMethod]
        public void Apply_HybridShape_ReadsTitleFromSuffixedProperty_AndContractTypeFromLocalizedFields()
        {
            var localizer = CreateLocalizer(new MultilingualSearchOptions
            {
                Enabled = true,
                DefaultCulture = "en-US",
                SupportedCultures = ["es"],
                LocalizedDisplayFields = ["Title", "ContractType"]
            });

            var job = new AzureJob
            {
                Title = "Senior Engineer",
                Title_Es = "Ingeniero Senior",
                ContractType = "Full Time",
                LocalizedFields =
                [
                    new AzureJobLocalizedField { Field = "ContractType", Culture = "es", Value = "Tiempo Completo" }
                ]
            };

            localizer.Apply(job, "es-ES");

            Assert.AreEqual("Ingeniero Senior", job.Title);
            Assert.AreEqual("Tiempo Completo", job.ContractType);
        }

        [TestMethod]
        public void Apply_LegacyUseCultureSpecificFields_SubstitutesSuffixedTitleAndDescription()
        {
            var localizer = CreateLocalizer(
                new MultilingualSearchOptions { Enabled = false },
                new AzureSearchConfig { UseCultureSpecificFields = true });

            var job = new AzureJob
            {
                Title = "Senior Engineer",
                Description = "Cool job",
                Title_Es = "Ingeniero Senior",
                Description_Es = "Trabajo genial"
            };

            localizer.Apply(job, "es");

            Assert.AreEqual("Ingeniero Senior", job.Title);
            Assert.AreEqual("Trabajo genial", job.Description);
        }
    }
}
