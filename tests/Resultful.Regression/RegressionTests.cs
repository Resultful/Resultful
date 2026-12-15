using System.Reflection;

namespace Resultful.Regression;

public sealed class RegressionTests
{
    public static TheoryData<PricingStyle, Scenario> Cases()
    {
        var cases = new TheoryData<PricingStyle, Scenario>();
        foreach (var style in Enum.GetValues<PricingStyle>())
        {
            foreach (var scenario in Scenarios.For(style))
                cases.Add(style, scenario);
        }

        return cases;
    }

    // One case per style and scenario: a failure names the scenario and shows its line.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Each_scenario_prints_its_expected_outcome(PricingStyle style, Scenario scenario)
    {
        _ = style;
        Assert.Equal(scenario.Expected, await Scenarios.RunAsync(scenario, TestContext.Current.CancellationToken));
    }

    // The lines in order, as they compare with #94's: the same IDs, in the same order, for each style.
    [Fact]
    public async Task The_printed_lines_are_the_expected_lines()
    {
        foreach (var style in Enum.GetValues<PricingStyle>())
            Assert.Equal(Scenarios.Expected(style), await Scenarios.RunAsync(style, TestContext.Current.CancellationToken));
    }

    // Built with -p:ResultfulPackageVersion, the suite must have run on that package, not on src/Resultful.
    [Fact]
    public void The_suite_ran_on_the_requested_build()
    {
        var requested = typeof(RegressionTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ResultfulPackageVersion").Value;
        var loaded = typeof(Result).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        TestContext.Current.SendDiagnosticMessage($"Resultful {loaded} from {typeof(Result).Assembly.Location}");
        Assert.StartsWith(string.IsNullOrEmpty(requested) ? "0.0.0-dev+" : $"{requested}+", loaded, StringComparison.Ordinal);
    }
}
