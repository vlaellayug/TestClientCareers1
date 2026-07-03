using Ph.Ats.MockAts.Drift;

namespace Ph.Ats.MockAts
{
    public sealed class FakeAtsConfig
    {
        public const string ConfigSectionName = "FakeAts";

        /// <summary>Number of random vacancies to generate on import.</summary>
        public int NumberOfVacancies { get; set; } = 300;

        /// <summary>When true, introduces an artificial delay between vacancy generation and response.</summary>
        public bool Delay { get; set; } = false;

        /// <summary>Length of the artificial delay in seconds.</summary>
        public int DelaySeconds { get; set; } = 2;

        /// <summary>Company name substituted into generated job descriptions.</summary>
        public string CompanyName { get; set; } = "Pendulum";

        /// <summary>
        /// When true, the <em>random</em> generated vacancies have their location coordinates stripped, so each
        /// location carries only City/Region/Country and no point. Use this to exercise the geocoding integration
        /// end-to-end against the mock ATS (geocoding only fills in <em>missing</em> points). Off by default — the
        /// mock normally supplies coordinates for every location. The hand-curated demo vacancies always keep
        /// their hardcoded points, so demos stay stable.
        /// </summary>
        public bool OmitLocationPoints { get; set; } = false;

        /// <summary>
        /// Optional drift simulation. Defaults are no-op — the mock ATS reports identical content on every fetch.
        /// Bump <see cref="MockAtsDriftConfig.Tick"/> in <c>appsettings.Local.json</c> (or via the <c>MockAtsDrift</c>
        /// API endpoint) to exercise the summary-skip fast-path against a moving target.
        /// </summary>
        public MockAtsDriftConfig Drift { get; set; } = new();
    }
}
