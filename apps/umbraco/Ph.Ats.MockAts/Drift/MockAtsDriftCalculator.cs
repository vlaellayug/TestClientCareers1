using Ph.Ats.MockAts.Models;

namespace Ph.Ats.MockAts.Drift
{
    /// <summary>
    /// Pure-function drift simulator for the mock ATS. Given a tick, a seed, and the candidate vacancy list,
    /// produces a deterministic set of mutations (updates, removals, additions) so the summary-skip fast-path
    /// can be exercised against a moving target without needing a live ATS sandbox.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "Deterministic" is the operative word: the same <c>(Tick, Seed, candidateIds, NumberOfVacancies, AddCount,
    /// RemoveCount, UpdatePercentage)</c> always yields the same result. There is no mutable state, no I/O, no
    /// background work — drift is computed on each fetch and discarded.
    /// </para>
    /// <para>
    /// Hand-curated demo vacancies (see <see cref="DemoVacancyGenerator"/>) are excluded from both the update
    /// and remove pools. They can still be retrieved as &quot;new&quot; on first import, but their
    /// <c>SourceUpdatedAt</c> never drifts and they're never hidden — keeps demo content stable across ticks.
    /// </para>
    /// </remarks>
    public static class MockAtsDriftCalculator
    {
        /// <summary>
        /// Ids of the hand-curated demo vacancies that must never be touched by drift. Sourced from
        /// <see cref="DemoVacancyGenerator"/>. Lower-cased for case-insensitive comparison.
        /// </summary>
        private static readonly HashSet<string> ProtectedDemoIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "r00407",
            "r00405-3",
            "mjg2mtywmde4j",
            "mtkwotg4mti4ngo",
            "ndyxmdi4ndmn",
            "mjyxmtgwmdkyx",
            "mtuyodexmjiymww",
            "conv-softengxy123",
            "conv-custsup576x",
            "conv-projman12965",
            "conv-medassxa362",
            "conv-storexyman362",
            "R-00462",
        };

        /// <summary>
        /// Computes the drift overlay for the supplied candidate ids.
        /// </summary>
        /// <param name="candidateIds">All vacancy ids visible in the current ATS — demos + random.</param>
        /// <param name="config">Drift configuration. Caller is responsible for short-circuiting when <see cref="MockAtsDriftConfig.IsActive"/> is false.</param>
        /// <returns>The resulting <see cref="MockAtsDriftResult"/> overlay.</returns>
        public static MockAtsDriftResult Calculate(IReadOnlyCollection<string> candidateIds, MockAtsDriftConfig config)
        {
            ArgumentNullException.ThrowIfNull(candidateIds);
            ArgumentNullException.ThrowIfNull(config);

            var result = new MockAtsDriftResult();

            if (!config.IsActive)
            {
                return result;
            }

            // Stable ordering means the same set of ids yields the same hash inputs each tick.
            var driftablePool = candidateIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && !ProtectedDemoIds.Contains(id))
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

            // --- Updates -----------------------------------------------------------------------------
            if (config.UpdatePercentage > 0 && driftablePool.Length > 0)
            {
                var threshold = Math.Min(100, Math.Max(0, config.UpdatePercentage));

                foreach (var id in driftablePool)
                {
                    // Per-(id, tick, seed) bucket 0..99. Below the threshold → bumped this tick.
                    var bucket = (uint)(StableHash(id, config.Tick, config.Seed, salt: 0x55554444) % 100u);
                    if (bucket < threshold)
                    {
                        // Compute a stable "minutes" offset to produce a tick-unique timestamp.
                        var offsetMinutes = (int)(StableHash(id, config.Tick, config.Seed, salt: 0x33332222) % 100_000u);
                        var bumped = BaselineUpdatedAt(config.Tick, config.Seed).AddMinutes(offsetMinutes);
                        result.Updates[id] = bumped;
                    }
                }
            }

            // --- Removes -----------------------------------------------------------------------------
            if (config.RemoveCount > 0 && driftablePool.Length > 0)
            {
                // Stable-rank the pool by (id, tick, seed) hash and take the top N. Different ticks pick
                // different jobs because the hash includes the tick.
                var ranked = driftablePool
                    .Select(id => new
                    {
                        Id = id,
                        Rank = StableHash(id, config.Tick, config.Seed, salt: 0x77778888),
                    })
                    .OrderBy(x => x.Rank)
                    .ThenBy(x => x.Id, StringComparer.Ordinal)
                    .Take(Math.Min(config.RemoveCount, driftablePool.Length))
                    .Select(x => x.Id);

                foreach (var id in ranked)
                {
                    result.Removals.Add(id);
                }
            }

            // --- Adds --------------------------------------------------------------------------------
            if (config.AddCount > 0)
            {
                for (int i = 0; i < config.AddCount; i++)
                {
                    // Ids look like "mock-drift-987654321-1-0" — obvious in logs, stable across runs, distinct
                    // from any RandomVacancyGenerator-produced id (those are base64-of-int + a single letter).
                    var id = $"mock-drift-{config.Seed}-{config.Tick}-{i}";
                    result.Additions.Add(id);
                }
            }

            return result;
        }

        /// <summary>
        /// Stable per-id baseline timestamp used as the "no-drift" <c>SourceUpdatedAt</c> for a vacancy.
        /// Falls out of the vacancy's <c>CreateDate</c> on the random-generated side; for added synthetic jobs,
        /// derive a stable offset from the id so the baseline is recoverable in tests.
        /// </summary>
        public static DateTime GetSyntheticCreateDate(string id, int seed)
        {
            var offsetHours = (int)(StableHash(id, tick: 0, seed: seed, salt: 0x11112222) % 720u); // up to ~30 days back
            return BaselineCreatedAtAnchor.AddHours(-(double)offsetHours);
        }

        /// <summary>
        /// Stable anchor for synthetic-job created timestamps. Fixed in time so test assertions remain stable
        /// across calendar dates. Picked well before the project's expected runtime so derived dates feel realistic.
        /// </summary>
        private static readonly DateTime BaselineCreatedAtAnchor = new(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Stable anchor for drift-update timestamps. Tied to the tick so different ticks produce different
        /// timestamps (otherwise two consecutive ticks could mint the same value and look like a hash collision).
        /// </summary>
        private static DateTime BaselineUpdatedAt(int tick, int seed)
        {
            // Anchor is fixed; offset is tick * 1 hour + seed-derived constant. Keeps every tick clearly distinct.
            return new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddHours(tick).AddMinutes(seed % 1_000);
        }

        /// <summary>
        /// FNV-1a-derived stable 32-bit hash over the id + numeric inputs. Plain <c>string.GetHashCode()</c>
        /// is randomised per-process in modern .NET, so we cannot use it for cross-run determinism.
        /// </summary>
        private static uint StableHash(string id, int tick, int seed, uint salt)
        {
            const uint fnvPrime = 16777619;
            uint h = 2166136261;

            foreach (var c in id)
            {
                h ^= c;
                h *= fnvPrime;
            }

            unchecked
            {
                h ^= (uint)tick;
                h *= fnvPrime;
                h ^= (uint)seed;
                h *= fnvPrime;
                h ^= salt;
                h *= fnvPrime;
            }

            return h;
        }
    }

    /// <summary>
    /// Result of a single <see cref="MockAtsDriftCalculator.Calculate"/> call.
    /// </summary>
    public sealed class MockAtsDriftResult
    {
        /// <summary>Existing job ids whose <c>SourceUpdatedAt</c> must be overlaid with the supplied value.</summary>
        public Dictionary<string, DateTime> Updates { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Existing job ids hidden from the summary list this tick (simulates "deleted from ATS").</summary>
        public HashSet<string> Removals { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Synthetic new ids to inject this tick (simulates "added to ATS").</summary>
        public List<string> Additions { get; } = [];
    }
}
