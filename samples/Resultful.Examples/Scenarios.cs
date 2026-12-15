using System.Reflection;

namespace Resultful.Examples;

public enum PricingStyle
{
    Open,
    Closed,
}

/// <summary>
/// One scenario: its ID (the same as #94's 0.3 shop, so the two outputs diff line by line), what it shows, the
/// outcome it must print, and the code that prints it.
/// </summary>
public sealed record Scenario(string Id, string Title, string Expected, Func<CancellationToken, Task<string>> Run)
{
    public static Scenario Of(string id, string title, string expected, Func<string> run) =>
        new(id, title, expected, _ => Task.FromResult(run()));

    /// <summary>A scenario of #94's that 0.2 can't express: it prints <c>n/a:</c> and what is missing.</summary>
    public static Scenario Gap(string id, string missing) =>
        Of(id, $"0.2 has {missing}", $"n/a:{missing}", () => $"n/a:{missing}");

    public override string ToString() => $"{Id} {Title}";
}

/// <summary>
/// The baseline scenarios. Each prints one line, "ID: outcome": <c>ok:value</c> is a success, <c>err:code</c> a
/// failure, <c>|</c> separates the cases a scenario tries, and <c>n/a:</c> marks what 0.2 can't do. S01–S19 and
/// N01–N05 (the hazards) are #94's IDs; B01–B05 cover 0.2 features the 0.3 shop doesn't use.
/// The scenarios are in Scenarios.Open.cs and Scenarios.Closed.cs (one per style) and Scenarios.Shared.cs.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Every scenario for <paramref name="style"/>, in ID order: S, then N, then B.</summary>
    public static IReadOnlyList<Scenario> For(PricingStyle style) =>
        [.. (style == PricingStyle.Open ? Open : Closed)
            .Concat(Shared)
            .Concat(Gaps)
            .OrderBy(s => "SNB".IndexOf(s.Id[0], StringComparison.Ordinal))
            .ThenBy(s => s.Id, StringComparer.Ordinal)];

    public static IReadOnlyList<string> Expected(PricingStyle style) => [.. For(style).Select(s => $"{s.Id}: {s.Expected}")];

    public static async Task<IReadOnlyList<string>> RunAsync(PricingStyle style, CancellationToken ct = default)
    {
        var lines = new List<string>();
        foreach (var scenario in For(style))
            lines.Add($"{scenario.Id}: {await RunAsync(scenario, ct).ConfigureAwait(false)}");
        return lines;
    }

    /// <summary>The scenario's outcome; one that throws prints <c>throws:</c> and the exception's type.</summary>
    public static async Task<string> RunAsync(Scenario scenario, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        try
        {
            return await scenario.Run(ct).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // a scenario that throws is recorded, not fatal
        catch (Exception ex)
#pragma warning restore CA1031
        {
            return $"throws:{ex.GetType().Name}";
        }
    }

    /// <summary>Which Resultful build ran: the informational version and where the assembly was loaded from.</summary>
    public static string Build()
    {
        var assembly = typeof(Result).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        return $"Resultful {version} from {assembly.Location}";
    }

    // The outcome formats every scenario shares.
    private static string Show(Result<decimal> r) => r.Match(v => $"ok:{Catalog.Money(v)}", Err);

    private static string Show(Result<decimal, ShopError> r) => r.Match(v => $"ok:{Catalog.Money(v)}", Err);

    private static string Err(IEnumerable<string> errors) => $"err:{string.Join(',', errors)}";

    private static string Err(ShopError error) => $"err:{error.Code()}";

    private const string LongNote = "a note that is much longer than the forty characters allowed";
}
