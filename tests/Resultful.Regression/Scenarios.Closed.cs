using Resultful.Examples;
namespace Resultful.Regression;

// The scenarios in the Result<T, ShopError> style (ClosedPricing). The same IDs as Scenarios.Open.cs; a failure keeps
// its leaf, so S08 can describe it.
public static partial class Scenarios
{
    private static IEnumerable<Scenario> Closed =>
    [
        Scenario.Of("S01", "a lookup succeeds", "ok:SKU-00002@10.00",
            () => ClosedPricing.Lookup("SKU-00002").Match(p => $"ok:{p.Sku}@{Catalog.Money(p.Price)}", Err)),

        Scenario.Of("S02", "a lookup fails", "err:sku.unknown",
            () => ClosedPricing.Lookup("SKU-99999").Match(p => $"ok:{p.Sku}", Err)),

        Scenario.Of("S03", "the chain runs every step", "ok:10.00 steps=3", () =>
        {
            var pricing = new ClosedPricing();
            return $"{Show(pricing.Place("SKU-00001", "4"))} steps={pricing.Steps}";
        }),

        Scenario.Of("S04", "a failure stops the chain", "err:sku.unknown steps=2", () =>
        {
            var pricing = new ClosedPricing();
            return $"{Show(pricing.Place("SKU-99999", "4"))} steps={pricing.Steps}";
        }),

        Scenario.Of("S05", "Map changes the value, MapError the error", "ok:20.00|err:QTY.RANGE", () =>
            Show(new ClosedPricing().Place("SKU-00001", "4").Map(v => v * 2)) + "|"
            + new ClosedPricing().Place("SKU-00001", "0").MapError(e => e.Code().ToUpperInvariant()).Match(_ => "ok", e => $"err:{e}")),

        new("S06", "the async chain", "ok:10.00|err:price.limit", async ct =>
            Show(await new ClosedPricing().PlaceAsync("SKU-00001", "4", ct).ConfigureAwait(false)) + "|"
            + Show(await new ClosedPricing().PlaceAsync("SKU-00002", "200", ct).ConfigureAwait(false))),

        Scenario.Of("S07", "the order form keeps every failure (widened to a list, merged by Plus)", "errs:qty.format,sku.unknown,note.length|ok", () =>
            ClosedCheck(new OrderRequest("SKU-99999", "x", LongNote)) + "|" + ClosedCheck(new OrderRequest("SKU-00001", "4", "fine"))),

        Scenario.Of("S08", "each kind of error, described from its leaf", "NotFound:SKU-99999|Invalid:qty/format|Limit:2000.00", () =>
            string.Join('|', FailingQuotes.Select(q => new ClosedPricing().Place(q.Sku, q.Qty).Match(_ => "ok", Describe)))),

        Scenario.Of("S12", "a JSON round trip without a converter turns any result into a zero success", "back:ok:0.00|ok:0.00", () =>
        {
            var pricing = new ClosedPricing();
            return $"back:{Show(JsonRoundTrip(pricing.Place("SKU-00001", "4")))}|{Show(JsonRoundTrip(pricing.Place("SKU-99999", "4")))}";
        }),

        Scenario.Of("N03", "reading the value of a failure", "n/a:no Value; ReturnOrFail throws the caller's InvalidOperationException", () =>
            ReadValue(() => new ClosedPricing().Place("SKU-99999", "4").ReturnOrFail(e => new InvalidOperationException(e.Message)))),
    ];

    private static string ClosedCheck(OrderRequest request) =>
        new ClosedPricing().Check(request).Match(_ => "ok", e => $"errs:{string.Join(',', e.Select(x => x.Code()))}");

    // The hierarchy isn't closed to the compiler, so the switch needs a discard arm.
    private static string Describe(ShopError error) => error switch
    {
        SkuNotFound n => $"NotFound:{n.Sku}",
        InvalidField i => $"Invalid:{i.Field}/{i.Rule}",
        OverLimit l => $"Limit:{Catalog.Money(l.Total)}",
        _ => $"Other:{error.Message}",
    };
}
