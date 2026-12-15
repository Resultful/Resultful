using Resultful.Examples;
namespace Resultful.Regression;

// The scenarios in the Result<T> style (OpenPricing). The errors are strings, so a failure only carries its code.
public static partial class Scenarios
{
    private static IEnumerable<Scenario> Open =>
    [
        Scenario.Of("S01", "a lookup succeeds", "ok:SKU-00002@10.00",
            () => OpenPricing.Lookup("SKU-00002").Match(p => $"ok:{p.Sku}@{Catalog.Money(p.Price)}", Err)),

        Scenario.Of("S02", "a lookup fails", "err:sku.unknown",
            () => OpenPricing.Lookup("SKU-99999").Match(p => $"ok:{p.Sku}", Err)),

        Scenario.Of("S03", "the chain runs every step", "ok:10.00 steps=3", () =>
        {
            var pricing = new OpenPricing();
            return $"{Show(pricing.Place("SKU-00001", "4"))} steps={pricing.Steps}";
        }),

        Scenario.Of("S04", "a failure stops the chain", "err:sku.unknown steps=2", () =>
        {
            var pricing = new OpenPricing();
            return $"{Show(pricing.Place("SKU-99999", "4"))} steps={pricing.Steps}";
        }),

        Scenario.Of("S05", "Map changes the value, MapError the error", "ok:20.00|err:QTY.RANGE", () =>
            Show(new OpenPricing().Place("SKU-00001", "4").Map(v => v * 2)) + "|"
            + new OpenPricing().Place("SKU-00001", "0").MapError(e => string.Join(',', e).ToUpperInvariant()).Match(_ => "ok", e => $"err:{e}")),

        new("S06", "the async chain", "ok:10.00|err:price.limit", async ct =>
            Show(await new OpenPricing().PlaceAsync("SKU-00001", "4", ct).ConfigureAwait(false)) + "|"
            + Show(await new OpenPricing().PlaceAsync("SKU-00002", "200", ct).ConfigureAwait(false))),

        Scenario.Of("S07", "the order form keeps every failure (Plus concatenates string errors)", "errs:qty.format,sku.unknown,note.length|ok", () =>
            OpenCheck(new OrderRequest("SKU-99999", "x", LongNote)) + "|" + OpenCheck(new OrderRequest("SKU-00001", "4", "fine"))),

        Scenario.Of("S08", "each kind of error, described: only the code is left", "Other:sku.unknown|Other:qty.format|Other:price.limit", () =>
            string.Join('|', FailingQuotes
                .Select(q => new OpenPricing().Place(q.Sku, q.Qty).Match(_ => "ok", e => $"Other:{string.Join(',', e)}")))),

        Scenario.Of("S12", "a JSON round trip without a converter turns any result into a zero success", "back:ok:0.00|ok:0.00", () =>
        {
            var pricing = new OpenPricing();
            return $"back:{Show(JsonRoundTrip(pricing.Place("SKU-00001", "4")))}|{Show(JsonRoundTrip(pricing.Place("SKU-99999", "4")))}";
        }),

        Scenario.Of("N03", "reading the value of a failure", "n/a:no Value; ReturnOrFail throws the caller's InvalidOperationException", () =>
            ReadValue(() => new OpenPricing().Place("SKU-99999", "4").ReturnOrFail(e => new InvalidOperationException(string.Join(',', e))))),
    ];

    private static string OpenCheck(OrderRequest request) =>
        new OpenPricing().Check(request).Match(_ => "ok", e => $"errs:{string.Join(',', e)}");
}
