using System.Text.Json;
using Resultful.Examples;
using Resultful.LINQ;

namespace Resultful.Regression;

// The scenarios that don't depend on the pricing style, then what #94 shows that 0.2 can't express.
public static partial class Scenarios
{
    private static IEnumerable<Scenario> Shared =>
    [
        // Options, values and equality.
        Scenario.Of("S09", "a discount is an Option", "some:0.10|none", () =>
            string.Join('|', DiscountCodes.Select(code => Catalog.Discount(code).Match(rate => $"some:{Catalog.Money(rate)}", _ => "none")))),

        Scenario.Of("S10", "a null value is still a success", "ok:null",
            () => ((string?)null).Ok().Match(v => $"ok:{v ?? "null"}", Err)),

        Scenario.Of("S11", "equality: no ==, and two equal string errors are different lists", "eq:True|False|False", () =>
        {
            Result<decimal> a = 10m.Ok(), b = 10m.Ok(), c = "sku.unknown", d = "sku.unknown";
            return $"eq:{a.Equals(b)}|{a.Equals(c)}|{c.Equals(d)}";
        }),

        // Nested errors.
        Scenario.Of("S17", "nested customer errors, switched level by level", "switch:ok:Ada,missing:C-9,suspended:C-2,unverified:C-3 match:Customer,CustomerNotFound,AccountError,AccountError", () =>
        {
            var results = CustomerIds.Select(Customers.Find).ToList();
            var matched = results.Select(r => r.Match(_ => "Customer", e => e is AccountError ? "AccountError" : e.GetType().Name));
            return $"switch:{string.Join(',', results.Select(Customers.Describe))} match:{string.Join(',', matched)}";
        }),

        Scenario.Of("S18", "widened to Result<T>, only the leaf's name survives", "widen:Ada,CustomerNotFound,Suspended,Unverified ctx:n/a", () =>
        {
            var widened = CustomerIds.Select(id => (Result<Customer>)Customers.Find(id).MapError(e => (IEnumerable<string>)[e.GetType().Name]));
            return $"widen:{string.Join(',', widened.Select(r => r.Match(c => c.Name, e => string.Join(',', e))))} ctx:n/a";
        }),

        // The hazards #94 makes errors or exceptions.
        Scenario.Of("N01", "default(Result<T>) is a success", "ok:0.00", () =>
        {
            Result<decimal> zero = default;
            return Show(zero);
        }),

        Scenario.Of("N02", "Ok() makes a success", "ok:hello", () => "hello".Ok().Match(v => $"ok:{v}", Err)),

        Scenario.Of("N02x", "a bare string converts to a failure, not a success", "err:hello", () =>
        {
            Result<string> r = "hello";
            return r.Match(v => $"ok:{v}", Err);
        }),

        Scenario.Of("N04", "default(Result<T, TError>) is a success", "ok:0.00", () =>
        {
            Result<decimal, ShopError> zero = default;
            return Show(zero);
        }),

        // 0.2 features the 0.3 shop doesn't use.
        Scenario.Of("B01", "query syntax over the chain", "linq:ok:10.00|err:sku.unknown",
            () => $"linq:{Show(Query("SKU-00001", "4"))}|{Show(Query("SKU-99999", "4"))}"),

        Scenario.Of("B02", "Check adds a rule without changing the value", "check:ok:4|err:qty.max", () =>
        {
            Result<int, ShopError> Capped(string qty) =>
                new ClosedPricing().ParseQty(qty).Check(q => q <= 100 ? Result.Ok<ShopError>() : new InvalidField("qty", "max"));
            return $"check:{Capped("4").Match(q => $"ok:{q}", Err)}|{Capped("500").Match(q => $"ok:{q}", Err)}";
        }),

        Scenario.Of("B03", "Unroll totals a cart and keeps every line's failure", "cart:ok:30.00|err:sku.unknown,price.limit",
            () => $"cart:{Cart(("SKU-00001", "4"), ("SKU-00002", "2"))}|{Cart(("SKU-99999", "1"), ("SKU-00002", "200"))}"),

        Scenario.Of("B04", "Tee: one side effect inside the pipeline, skipped on failure", "tee:ok:10.00,err:sku.unknown audit:SKU-00001x4", () =>
        {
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
        }),

        Scenario.Of("B05", "Sequence runs checks in order and stops at the first failure", "sequence:ok|err:qty.format", () =>
        {
            VoidResult<ShopError> Valid(string qty) => new ClosedPricing().ParseQty(qty).DiscardValue();
            string Run(string qty) => Result.Sequence(() => Valid("1"), () => Valid(qty)).Match(_ => "ok", Err);
            return $"sequence:{Run("4")}|{Run("x")}";
        }),
    ];

    private static IEnumerable<Scenario> Gaps =>
    [
        Scenario.Gap("S13", "no error context"),
        Scenario.Gap("S14", "no Result.Try"),
        Scenario.Gap("S15", "no generated Match/Switch/TryMap"),
        Scenario.Gap("S16", "no result shapes"),
        Scenario.Gap("S19", "no JSON converter for results"),
        Scenario.Gap("N05", "no result shapes"),
    ];

    private static readonly string[] DiscountCodes = ["SAVE10", "NOPE"];

    private static readonly string[] CustomerIds = ["C-1", "C-9", "C-2", "C-3"];

    // One quote per kind of failure: an unknown SKU, a bad quantity, a total over the limit.
    private static readonly (string Sku, string Qty)[] FailingQuotes = [("SKU-99999", "4"), ("SKU-00001", "x"), ("SKU-00002", "200")];

    private static Result<decimal, ShopError> Query(string sku, string qty)
    {
        var pricing = new ClosedPricing();
        return from q in pricing.ParseQty(qty)
               from line in pricing.ToLine(sku, q)
               from total in pricing.Price(line)
               select total;
    }

    private static string Cart(params (string Sku, string Qty)[] lines) =>
        lines.Select(l => new ClosedPricing().Place(l.Sku, l.Qty).MapError(e => e.Code()))
            .Unroll((a, b) => $"{a},{b}")
            .Map(totals => totals.Sum())
            .Match(v => $"ok:{Catalog.Money(v)}", e => $"err:{e}");

    // 0.2 has no Value: the nearest read is ReturnOrFail, where the caller builds the exception.
    private static string ReadValue(Func<decimal> read)
    {
        try
        {
            return $"ok:{Catalog.Money(read())}";
        }
        catch (InvalidOperationException ex)
        {
            return $"n/a:no Value; ReturnOrFail throws the caller's {ex.GetType().Name}";
        }
    }

    // 0.2 ships no converter: System.Text.Json writes a result as {} and reads {} back as the zero value, a success.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

#pragma warning disable IL2026, IL3050 // reflection-based on purpose: this is what an app gets without a converter
    private static T JsonRoundTrip<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json)!;
#pragma warning restore IL2026, IL3050
}
