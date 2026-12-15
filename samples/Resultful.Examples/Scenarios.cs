using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Resultful.LINQ;

namespace Resultful.Examples;

public enum PricingStyle
{
    Open,
    Closed,
}

/// <summary>
/// The baseline scenarios: one "ID: value" line each. S01–S19 and N01–N05 are #94's IDs, so the 0.2 and 0.3 outputs
/// diff line by line; "n/a:" marks what 0.2 can't express. B01–B05 cover 0.2 families the 0.3 shop doesn't use.
/// </summary>
public static class Scenarios
{
    private static readonly string[] Common =
    [
        "S01: ok:SKU-00002@10.00",
        "S02: err:sku.unknown",
        "S03: ok:10.00 steps=3",
        "S04: err:sku.unknown steps=2",
        "S05: ok:20.00|err:QTY.RANGE",
        "S06: ok:10.00|err:price.limit",
        "S07: errs:qty.format,sku.unknown,note.length|ok",
        "S08: NotFound:SKU-99999|Invalid:qty/format|Limit:2000.00",
        "S09: some:0.10|none",
        "S10: ok:null",
        "S11: eq:True|False|False",
        "S12: back:ok:0.00|ok:0.00",
        "S13: n/a:no error context",
        "S14: n/a:no Result.Try",
        "S15: n/a:no generated Match/Switch/TryMap",
        "S16: n/a:no result shapes",
        "S17: switch:ok:Ada,missing:C-9,suspended:C-2,unverified:C-3 match:Customer,CustomerNotFound,AccountError,AccountError",
        "S18: widen:Ada,CustomerNotFound,Suspended,Unverified ctx:n/a",
        "S19: n/a:no JSON converter for results",
        "N01: ok:0.00",
        "N02: ok:hello",
        "N02x: err:hello",
        "N03: n/a:no Value; ReturnOrFail throws the caller's InvalidOperationException",
        "N04: ok:0.00",
        "N05: n/a:no result shapes",
        "B01: linq:ok:10.00|err:sku.unknown",
        "B02: check:ok:4|err:qty.max",
        "B03: cart:ok:30.00|err:sku.unknown,price.limit",
        "B04: tee:ok:10.00,err:sku.unknown audit:SKU-00001x4",
        "B05: sequence:ok|err:qty.format",
    ];

    // The open style's errors are bare codes: the leaf's data (the SKU, the field, the total) is gone.
    private static readonly Dictionary<string, string> OpenOverrides = new()
    {
        ["S08"] = "S08: Other:sku.unknown|Other:qty.format|Other:price.limit",
        ["S12"] = "S12: back:ok:0.00|ok:0.00",
    };

    public static IReadOnlyList<string> Expected(PricingStyle style) =>
        style == PricingStyle.Open
            ? Common.Select(line => OpenOverrides.GetValueOrDefault(line[..line.IndexOf(':', StringComparison.Ordinal)], line)).ToList()
            : Common;

    private const string LongNote = "a note that is much longer than the forty characters allowed";

    /// <summary>Which Resultful build ran: the informational version and where the assembly was loaded from.</summary>
    public static string Build()
    {
        var assembly = typeof(Result).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        return $"Resultful {version} from {assembly.Location}";
    }

    public static async Task<IReadOnlyList<string>> RunAsync(PricingStyle style, CancellationToken ct = default)
    {
        var open = style == PricingStyle.Open;
        var lines = new List<string>();
        void Add(string id, Func<string> run) => lines.Add($"{id}: {Guard(run)}");

        Add("S01", () => open
            ? OpenPricing.Lookup("SKU-00002").Match(p => $"ok:{p.Sku}@{Catalog.Money(p.Price)}", Err)
            : ClosedPricing.Lookup("SKU-00002").Match(p => $"ok:{p.Sku}@{Catalog.Money(p.Price)}", Err));
        Add("S02", () => open
            ? OpenPricing.Lookup("SKU-99999").Match(p => $"ok:{p.Sku}", Err)
            : ClosedPricing.Lookup("SKU-99999").Match(p => $"ok:{p.Sku}", Err));
        Add("S03", () => Place(open, "SKU-00001", "4"));
        Add("S04", () => Place(open, "SKU-99999", "4"));
        Add("S05", () => open
            ? $"{Show(new OpenPricing().Place("SKU-00001", "4").Map(v => v * 2))}|"
              + new OpenPricing().Place("SKU-00001", "0").MapError(e => string.Join(',', e).ToUpperInvariant()).Match(_ => "ok", e => $"err:{e}")
            : $"{Show(new ClosedPricing().Place("SKU-00001", "4").Map(v => v * 2))}|"
              + new ClosedPricing().Place("SKU-00001", "0").MapError(e => e.Code().ToUpperInvariant()).Match(_ => "ok", e => $"err:{e}"));
        lines.Add($"S06: {await PlaceAsync(open, "SKU-00001", "4", ct).ConfigureAwait(false)}|{await PlaceAsync(open, "SKU-00002", "200", ct).ConfigureAwait(false)}");
        Add("S07", () => $"{Check(open, new OrderRequest("SKU-99999", "x", LongNote))}|{Check(open, new OrderRequest("SKU-00001", "4", "fine"))}");
        Add("S08", () => Describe(open));
        Add("S09", () => $"{Discount("SAVE10")}|{Discount("NOPE")}");
        Add("S10", () => ((string?)null).Ok().Match(v => $"ok:{v ?? "null"}", Err));
        Add("S11", () =>
        {
            // No == on results: Equals compares the OneOf inside, and two string-error lists are different objects.
            Result<decimal> a = 10m.Ok(), b = 10m.Ok(), c = "sku.unknown", d = "sku.unknown";
            return $"eq:{a.Equals(b)}|{a.Equals(c)}|{c.Equals(d)}";
        });
        Add("S12", () => RoundTrip(open));
        Add("S13", () => "n/a:no error context");
        Add("S14", () => "n/a:no Result.Try");
        Add("S15", () => "n/a:no generated Match/Switch/TryMap");
        Add("S16", () => "n/a:no result shapes");
        Add("S17", Nested);
        Add("S18", Widened);
        Add("S19", () => "n/a:no JSON converter for results");
        Add("N01", () =>
        {
            Result<decimal> zero = default;
            return Show(zero);
        });
        Add("N02", () => "hello".Ok().Match(v => $"ok:{v}", Err));
        Add("N02x", () =>
        {
            Result<string> r = "hello"; // a bare string is a failure, not a success
            return r.Match(v => $"ok:{v}", Err);
        });
        Add("N03", () =>
        {
            // 0.2 has no Value: the nearest read is ReturnOrFail, where the caller builds the exception.
            try
            {
                _ = open
                    ? new OpenPricing().Place("SKU-99999", "4").ReturnOrFail(e => new InvalidOperationException(string.Join(',', e)))
                    : new ClosedPricing().Place("SKU-99999", "4").ReturnOrFail(e => new InvalidOperationException(e.Message));
                return "ok";
            }
            catch (InvalidOperationException ex)
            {
                return $"n/a:no Value; ReturnOrFail throws the caller's {ex.GetType().Name}";
            }
        });
        Add("N04", () =>
        {
            Result<decimal, ShopError> zero = default;
            return Show(zero);
        });
        Add("N05", () => "n/a:no result shapes");
        Add("B01", () => $"linq:{Show(Query("SKU-00001", "4"))}|{Show(Query("SKU-99999", "4"))}");
        Add("B02", () =>
        {
            var pricing = new ClosedPricing();
            Result<int, ShopError> Capped(string qty) => pricing.ParseQty(qty).Check(q => q <= 100 ? Result.Ok<ShopError>() : new InvalidField("qty", "max"));
            return $"check:{Capped("4").Match(q => $"ok:{q}", Err)}|{Capped("500").Match(q => $"ok:{q}", Err)}";
        });
        Add("B03", () => $"cart:{Cart(("SKU-00001", "4"), ("SKU-00002", "2"))}|{Cart(("SKU-99999", "1"), ("SKU-00002", "200"))}");
        Add("B04", () =>
        {
            // One side effect inside the pipeline: Tee sees the line on the success path and passes it on unchanged.
            var audit = new List<string>();
            Result<decimal, ShopError> Priced(string sku)
            {
                var pricing = new ClosedPricing();
                return pricing.ParseQty("4")
                    .Bind(q => pricing.ToLine(sku, q))
                    .Tee(line => audit.Add($"{line.Product.Sku}x{line.Qty}"))
                    .Bind(pricing.Price);
            }

            return $"tee:{Show(Priced("SKU-00001"))},{Show(Priced("SKU-99999"))} audit:{string.Join(',', audit)}";
        });
        Add("B05", () =>
        {
            VoidResult<ShopError> Valid(string qty) => new ClosedPricing().ParseQty(qty).DiscardValue();
            return $"sequence:{Seq("4")}|{Seq("x")}";

            string Seq(string qty) => Result.Sequence(() => Valid("1"), () => Valid(qty)).Match(_ => "ok", Err);
        });
        return lines;
    }

    private static string Guard(Func<string> run)
    {
        try
        {
            return run();
        }
#pragma warning disable CA1031 // a scenario that throws is recorded, not fatal
        catch (Exception ex)
#pragma warning restore CA1031
        {
            return $"throws:{ex.GetType().Name}";
        }
    }

    private static string Err(IEnumerable<string> errors) => $"err:{string.Join(',', errors)}";

    private static string Err(ShopError error) => $"err:{error.Code()}";

    private static string Show(Result<decimal> r) => r.Match(v => $"ok:{Catalog.Money(v)}", Err);

    private static string Show(Result<decimal, ShopError> r) => r.Match(v => $"ok:{Catalog.Money(v)}", Err);

    private static string Place(bool open, string sku, string qty)
    {
        if (open)
        {
            var pricing = new OpenPricing();
            return $"{Show(pricing.Place(sku, qty))} steps={pricing.Steps}";
        }

        var closed = new ClosedPricing();
        return $"{Show(closed.Place(sku, qty))} steps={closed.Steps}";
    }

    private static async Task<string> PlaceAsync(bool open, string sku, string qty, CancellationToken ct) => open
        ? Show(await new OpenPricing().PlaceAsync(sku, qty, ct).ConfigureAwait(false))
        : Show(await new ClosedPricing().PlaceAsync(sku, qty, ct).ConfigureAwait(false));

    private static string Check(bool open, OrderRequest request) => open
        ? new OpenPricing().Check(request).Match(_ => "ok", e => $"errs:{string.Join(',', e)}")
        : new ClosedPricing().Check(request).Match(_ => "ok", e => $"errs:{string.Join(',', e.Select(x => x.Code()))}");

    // Each kind of error, described. The open style only has the code left.
    private static string Describe(bool open)
    {
        ShopError[] errors = [new SkuNotFound("SKU-99999"), new InvalidField("qty", "format"), new OverLimit(2000m)];
        return string.Join('|', errors.Select(e => open ? $"Other:{e.Code()}" : Describe(e)));
    }

    private static string Describe(ShopError error) => error switch
    {
        SkuNotFound n => $"NotFound:{n.Sku}",
        InvalidField i => $"Invalid:{i.Field}/{i.Rule}",
        OverLimit l => $"Limit:{Catalog.Money(l.Total)}",
        _ => $"Other:{error.Message}",
    };

    private static string Discount(string code) => Catalog.Discount(code).Match(rate => $"some:{Catalog.Money(rate)}", _ => "none");

    private static readonly string[] CustomerIds = ["C-1", "C-9", "C-2", "C-3"];

    private static string Nested()
    {
        var results = CustomerIds.Select(Customers.Find).ToList();
        var matched = results.Select(r => r.Match(_ => "Customer", e => e is AccountError ? "AccountError" : e.GetType().Name));
        return $"switch:{string.Join(',', results.Select(Customers.Describe))} match:{string.Join(',', matched)}";
    }

    // Widened to Result<Customer>, the error has to become strings: the leaf's type name is all that is left.
    private static string Widened()
    {
        var widened = CustomerIds.Select(id => (Result<Customer>)Customers.Find(id).MapError(e => (IEnumerable<string>)[e.GetType().Name]));
        return $"widen:{string.Join(',', widened.Select(r => r.Match(c => c.Name, e => string.Join(',', e))))} ctx:n/a";
    }

    // 0.2 ships no converter: System.Text.Json writes a result as {} and reads {} back as the zero value, a success.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { IncludeFields = false, DefaultIgnoreCondition = JsonIgnoreCondition.Never };

    private static string RoundTrip(bool open)
    {
        if (open)
        {
            var pricing = new OpenPricing();
            return $"back:{Show(Back(pricing.Place("SKU-00001", "4")))}|{Show(Back(pricing.Place("SKU-99999", "4")))}";
        }

        var closed = new ClosedPricing();
        return $"back:{Show(Back(closed.Place("SKU-00001", "4")))}|{Show(Back(closed.Place("SKU-99999", "4")))}";
    }

#pragma warning disable IL2026, IL3050 // reflection-based on purpose: this is what an app gets without a converter
    private static T Back<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json)!;
#pragma warning restore IL2026, IL3050

    private static Result<decimal, ShopError> Query(string sku, string qty)
    {
        var pricing = new ClosedPricing();
        return from q in pricing.ParseQty(qty)
               from line in pricing.ToLine(sku, q)
               from total in pricing.Price(line)
               select total;
    }

    // Price every line and total them; Unroll with a merge keeps every line's failure.
    private static string Cart(params (string Sku, string Qty)[] lines) =>
        lines.Select(l => new ClosedPricing().Place(l.Sku, l.Qty).MapError(e => e.Code()))
            .Unroll((a, b) => $"{a},{b}")
            .Map(totals => totals.Sum())
            .Match(v => $"ok:{Catalog.Money(v)}", e => $"err:{e}");
}
