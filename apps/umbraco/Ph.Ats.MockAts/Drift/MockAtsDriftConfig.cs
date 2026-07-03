namespace Ph.Ats.MockAts.Drift
{
    /// <summary>
    /// Optional drift simulation for <see cref="FakeAtsConfig"/>. Defaults are all-zero — when unconfigured,
    /// the mock ATS behaves exactly as before (no <c>SourceUpdatedAt</c> changes, no added jobs, no removed jobs).
    /// Bump <see cref="Tick"/> via <c>appsettings.Local.json</c> or the <c>MockAtsDrift</c> API endpoint to
    /// simulate a real ATS's content changing between imports — the primary use case is exercising the
    /// summary-skip fast-path with realistic deltas without needing access to a live ATS sandbox.
    /// </summary>
    /// <remarks>
    /// Drift is computed as a pure function of <c>(Tick, Seed, NumberOfVacancies, ...)</c>. No state persists
    /// across runs: bumping the Tick is the only operator action needed, and the same Tick always yields the
    /// same drift. See <see cref="MockAtsDriftCalculator"/>.
    /// </remarks>
    public sealed class MockAtsDriftConfig
    {
        /// <summary>
        /// Drift tick. Zero (default) disables drift entirely — the ATS reports identical content every fetch.
        /// Each non-zero value produces a deterministic, reproducible set of updates / additions / removals.
        /// Increment between imports to simulate "the ATS has changed since last time."
        /// </summary>
        public int Tick { get; set; } = 0;

        /// <summary>
        /// Percentage (0-100) of existing vacancies whose <c>SourceUpdatedAt</c> is bumped on the current tick.
        /// Selection of which jobs is deterministic given the tick + seed. Demo vacancies (the curated ones in
        /// <see cref="DemoVacancyGenerator"/>) are excluded from selection to keep demos stable.
        /// </summary>
        public int UpdatePercentage { get; set; } = 0;

        /// <summary>
        /// Count of synthetic "new" jobs to inject into the summary list on the current tick. Ids are of the form
        /// <c>mock-drift-{Seed}-{Tick}-{i}</c> so they're collision-free across ticks and obvious in logs.
        /// </summary>
        public int AddCount { get; set; } = 0;

        /// <summary>
        /// Count of existing vacancies to hide from the summary list on the current tick. The diff loop will then
        /// treat them as deleted on the source side. Demo vacancies are excluded — the curated demos are never
        /// removed. The delete-cap safety still applies, so a large value can intentionally trigger a cap abort
        /// (useful for verifying the safety net).
        /// </summary>
        public int RemoveCount { get; set; } = 0;

        /// <summary>
        /// Independent seed for drift selection so it doesn't disturb the existing vacancy-content seed. Change it
        /// to get a different mutation pattern at the same Tick.
        /// </summary>
        public int Seed { get; set; } = 987654321;

        /// <summary>
        /// When true, <see cref="MockAtsDriftCalculator.GetSummaryFailure"/> short-circuits the summary fetch to
        /// simulate an ATS outage (a Danger alert is returned with no data). The import will abort via the
        /// summary-fetch-failure guard. Off by default — only flip on when explicitly testing the abort.
        /// </summary>
        public bool SimulateSummaryFailure { get; set; } = false;

        /// <summary>
        /// Convenience: true when any drift knob is engaged. Used by the vacancy service to skip the calculator
        /// entirely on the common "no drift" path.
        /// </summary>
        public bool IsActive =>
            this.Tick != 0 &&
            (this.UpdatePercentage > 0 || this.AddCount > 0 || this.RemoveCount > 0);
    }
}
