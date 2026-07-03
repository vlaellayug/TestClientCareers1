using FluentAssertions;
using Ph.Ats.MockAts.Drift;

namespace Ph.Import.Tests.MockAts;

/// <summary>
/// The drift calculator is the reproducibility backbone of the mock-ATS summary-skip story — bump the tick in
/// config and the next import sees a deterministic set of mutations. These tests pin that determinism: same
/// inputs → same outputs, different ticks → different mutations, demos never touched, all knobs disabled →
/// no-op.
/// </summary>
[TestClass]
public class MockAtsDriftCalculatorTests
{
    private static readonly string[] SampleCandidates =
    [
        // First three are demos — must never be mutated.
        "r00407", "conv-softengxy123", "R-00462",
        // The rest are stand-ins for random-generated ids (base64-ish, mixed case).
        "AbC123x", "DeF456y", "GhI789z",
        "JkL012a", "MnO345b", "PqR678c",
        "StU901d", "VwX234e", "YzA567f",
    ];

    [TestMethod]
    public void Calculate_WhenAllZeros_ReturnsEmptyResult()
    {
        var config = new MockAtsDriftConfig(); // defaults all-zero

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        result.Updates.Should().BeEmpty();
        result.Removals.Should().BeEmpty();
        result.Additions.Should().BeEmpty();
        config.IsActive.Should().BeFalse(because: "the no-drift path is the default for demos and dev");
    }

    [TestMethod]
    public void Calculate_WhenTickZero_IsAlwaysNoOpRegardlessOfOtherKnobs()
    {
        // Tick=0 is the explicit "drift is off" sentinel. The calculator must respect it even if other knobs
        // happen to be set, so committing a 50%-update config to source control can't accidentally trigger drift
        // on every dev machine — the operator must positively raise the tick.
        var config = new MockAtsDriftConfig
        {
            Tick = 0,
            UpdatePercentage = 50,
            AddCount = 5,
            RemoveCount = 3,
        };

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        result.Updates.Should().BeEmpty();
        result.Removals.Should().BeEmpty();
        result.Additions.Should().BeEmpty();
    }

    [TestMethod]
    public void Calculate_DemoVacanciesAreNeverUpdatedOrRemoved()
    {
        var config = new MockAtsDriftConfig
        {
            Tick = 1,
            UpdatePercentage = 100, // pick literally everything in the eligible pool
            RemoveCount = SampleCandidates.Length, // try to remove everything too
        };

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        var demoIds = new[] { "r00407", "conv-softengxy123", "R-00462" };

        foreach (var demoId in demoIds)
        {
            result.Updates.Should().NotContainKey(demoId, because: "demo vacancy timestamps must stay stable for demos");
            result.Removals.Should().NotContain(demoId, because: "demos must never be hidden from the summary");
        }
    }

    [TestMethod]
    public void Calculate_IsDeterministic_SameInputsProduceSameOutputs()
    {
        var config = new MockAtsDriftConfig { Tick = 7, UpdatePercentage = 50, AddCount = 2, RemoveCount = 1, Seed = 42 };

        var first = MockAtsDriftCalculator.Calculate(SampleCandidates, config);
        var second = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        first.Updates.Should().BeEquivalentTo(second.Updates);
        first.Removals.Should().BeEquivalentTo(second.Removals);
        first.Additions.Should().BeEquivalentTo(second.Additions);
    }

    [TestMethod]
    public void Calculate_DifferentTicksPickDifferentJobs()
    {
        var configA = new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 20, Seed = 42 };
        var configB = new MockAtsDriftConfig { Tick = 2, UpdatePercentage = 20, Seed = 42 };

        var a = MockAtsDriftCalculator.Calculate(SampleCandidates, configA);
        var b = MockAtsDriftCalculator.Calculate(SampleCandidates, configB);

        // It's vanishingly improbable both ticks select the same jobs given our small pool, but we don't assert
        // total inequality — that'd be brittle. We assert "the union grows beyond either side alone" which is
        // weak enough to be stable yet strong enough to confirm the tick actually does something.
        var union = a.Updates.Keys.Concat(b.Updates.Keys).Distinct().Count();
        union.Should().BeGreaterThan(a.Updates.Count, because: "different ticks must pick at least some different jobs");
    }

    [TestMethod]
    public void Calculate_DifferentSeedsPickDifferentJobs()
    {
        var configA = new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 20, Seed = 1 };
        var configB = new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 20, Seed = 2 };

        var a = MockAtsDriftCalculator.Calculate(SampleCandidates, configA);
        var b = MockAtsDriftCalculator.Calculate(SampleCandidates, configB);

        var union = a.Updates.Keys.Concat(b.Updates.Keys).Distinct().Count();
        union.Should().BeGreaterThan(a.Updates.Count);
    }

    [TestMethod]
    public void Calculate_AddCount_GeneratesObviousSyntheticIds()
    {
        var config = new MockAtsDriftConfig { Tick = 3, AddCount = 4, Seed = 99 };

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        result.Additions.Should().HaveCount(4);
        result.Additions.Should().AllSatisfy(id => id.Should().StartWith("mock-drift-99-3-"),
            because: "the prefix should be obvious in logs and collision-free across (Seed, Tick)");
        result.Additions.Should().OnlyHaveUniqueItems();
    }

    [TestMethod]
    public void Calculate_RemoveCount_CapsAtPoolSize()
    {
        var config = new MockAtsDriftConfig { Tick = 1, RemoveCount = 9999, Seed = 1 };

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        var driftablePoolSize = SampleCandidates.Length - 3; // minus the 3 demos
        result.Removals.Should().HaveCount(driftablePoolSize, because: "the calculator must not request more removals than the eligible pool allows");
    }

    [TestMethod]
    public void Calculate_UpdatePercentage100_BumpsEveryNonDemo()
    {
        var config = new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 100 };

        var result = MockAtsDriftCalculator.Calculate(SampleCandidates, config);

        // Pool excludes 3 demos.
        result.Updates.Should().HaveCount(SampleCandidates.Length - 3);
        result.Updates.Values.Should().OnlyContain(d => d.Kind == DateTimeKind.Utc, because: "drifted timestamps must be UTC for cross-ATS portability");
    }

    [TestMethod]
    public void Calculate_UpdatedTimestampsAreUniquePerTick()
    {
        // Two ticks producing the same timestamp would be indistinguishable from a stale storage record,
        // defeating the test scenarios we're enabling.
        var first = MockAtsDriftCalculator.Calculate(SampleCandidates, new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 100, Seed = 1 });
        var second = MockAtsDriftCalculator.Calculate(SampleCandidates, new MockAtsDriftConfig { Tick = 2, UpdatePercentage = 100, Seed = 1 });

        // For each (id) that was bumped on both ticks, the timestamps must differ.
        foreach (var id in first.Updates.Keys.Intersect(second.Updates.Keys))
        {
            first.Updates[id].Should().NotBe(second.Updates[id], because: $"id {id} was bumped on both ticks but ended up with the same timestamp");
        }
    }

    [TestMethod]
    public void Calculate_EmptyCandidatePool_DoesNotThrow()
    {
        var config = new MockAtsDriftConfig { Tick = 1, UpdatePercentage = 100, RemoveCount = 5, AddCount = 2 };

        var result = MockAtsDriftCalculator.Calculate(Array.Empty<string>(), config);

        // Updates and Removals require source ids — pool empty → both empty.
        result.Updates.Should().BeEmpty();
        result.Removals.Should().BeEmpty();
        // Additions don't depend on the pool — synthetic ids are generated regardless.
        result.Additions.Should().HaveCount(2);
    }
}
