using HubWarden.Core.Health;
using HubWarden.Presentation.Home;

namespace HubWarden.Tests.Home;

public sealed class HealthScoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_healthy_pc_scores_100()
    {
        var result = HealthScore.Compute(
            new HealthSnapshot(
                new DiskHealth(Now, @"C:\", 50, 100, []),
                new DriverHealth(Now, 40, 0, 3),
                new VulnerabilityHealth(Now, Now, 0, 0, 4, []),
                new RegistryHealth(Now, 0, 2, 0)),
            Now);

        Assert.Equal(100, result.Score);
        Assert.Equal("Good shape", result.Label);
        Assert.Empty(result.Actions);
        Assert.All(result.TabKinds.Values, k => Assert.Equal("Good", k));
    }

    [Fact]
    public void Sure_findings_lower_the_score_with_caps_and_the_biggest_action_first()
    {
        var result = HealthScore.Compute(
            new HealthSnapshot(
                new DiskHealth(Now, @"C:\", 96, 100, []),
                new DriverHealth(Now, 40, 1, 0),
                new VulnerabilityHealth(Now, Now, 10, 3, 50, []),
                new RegistryHealth(Now, 25, 9, 1)),
            Now);

        // cve: 30 (cap) + 20 (cap) ; disk 10 ; drivers 5 ; registry 5 + 3
        Assert.Equal(100 - 30 - 20 - 10 - 5 - 5 - 3, result.Score);
        Assert.Equal("At risk", result.Label);
        Assert.Equal("Critical", result.Kind);
        Assert.Equal("cve", result.Actions[0].TabId);
        Assert.Equal(30, result.Actions[0].Points);
        Assert.Equal("Critical", result.TabKinds["cve"]);
        Assert.Equal("Critical", result.TabKinds["disk"]);
    }

    [Fact]
    public void To_check_items_never_count()
    {
        var result = HealthScore.Compute(
            new HealthSnapshot(Vulnerabilities: new VulnerabilityHealth(Now, Now, 0, 0, 30, []), Registry: new RegistryHealth(Now, 0, 12, 0)),
            Now);

        Assert.Equal(100, result.Score);
    }

    [Fact]
    public void Old_results_are_not_counted_but_flagged()
    {
        var result = HealthScore.Compute(new HealthSnapshot(Drivers: new DriverHealth(Now.AddDays(-20), 40, 2, 0)), Now);

        Assert.Equal(100, result.Score);
        Assert.Equal(["drivers"], result.Stale);
        Assert.Equal("Neutral", result.TabKinds["drivers"]);
    }

    [Fact]
    public void Without_the_vulnerability_database_nothing_is_assumed()
    {
        var result = HealthScore.Compute(new HealthSnapshot(Vulnerabilities: new VulnerabilityHealth(Now, null, 0, 0, 0, [])), Now);

        Assert.Equal(100, result.Score);
        Assert.Equal("Neutral", result.TabKinds["cve"]);
    }
}
