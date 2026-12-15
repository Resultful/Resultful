using Resultful.Examples;
using Resultful.LINQ;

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

        // 0.2 features the 0.3 shop doesn't use, in this style.
        Scenario.Of("B01", "query syntax over the chain", "linq:ok:10.00|err:sku.unknown", () =>
        {
            Result<decimal, ShopError> Query(string sku, string qty)
            {
                var pricing = new ClosedPricing();
                return from q in pricing.ParseQty(qty)
                       from line in pricing.ToLine(sku, q)
                       from total in pricing.Price(line)
                       select total;
            }

            return $"linq:{Show(Query("SKU-00001", "4"))}|{Show(Query("SKU-99999", "4"))}";
        }),

        Scenario.Of("B02", "Check adds a rule without changing the value", "check:ok:4|err:qty.max", () =>
        {
            Result<int, ShopError> Capped(string qty) =>
                new ClosedPricing().ParseQty(qty).Check(q => q <= 100 ? Result.Ok<ShopError>() : new InvalidField("qty", "max"));
            return $"check:{Capped("4").Match(q => $"ok:{q}", Err)}|{Capped("500").Match(q => $"ok:{q}", Err)}";
        }),

        Scenario.Of("B03", "Unroll totals a cart and keeps every line's failure", "cart:ok:30.00|err:sku.unknown,price.limit", () =>
        {
            string Cart(params (string Sku, string Qty)[] lines) =>
                lines.Select(l => new ClosedPricing().Place(l.Sku, l.Qty).MapError(e => e.Code()))
                    .Unroll((a, b) => $"{a},{b}")
                    .Map(totals => totals.Sum())
                    .Match(v => $"ok:{Catalog.Money(v)}", e => $"err:{e}");
            return $"cart:{Cart(("SKU-00001", "4"), ("SKU-00002", "2"))}|{Cart(("SKU-99999", "1"), ("SKU-00002", "200"))}";
        }),

        Scenario.Of("B06", "reserving stock: a VoidResult per line, combined", "each:ok,sku.unknown,qty.stock first:sku.unknown all:lines.sku.unknown+qty.stock plus:qty.stock then:sku.unknown", () =>
        {
            VoidResult<ShopError>[] lines = [Reserve("SKU-00001", 4), Reserve("SKU-99999", 1), Reserve("SKU-00002", 5)];
            var each = string.Join(',', lines.Select(Code));
            var first = Code(Result.ReduceUntil(lines));
            var all = Code(lines.Reduce(Merge));
            var plus = Code(lines[0].Plus(lines[2], Merge));
            var then = Code(lines[0].Then(() => lines[1], () => lines[2]));
            return $"each:{each} first:{first} all:{all} plus:{plus} then:{then}";
        }),

        Scenario.Of("B07", "a reservation becomes the order line", "line:ok:10.00|err:qty.stock held:SKU-00001 as:held tagged:stock:qty.stock both:qty.stock", () =>
        {
            var held = new List<string>();
            string Line(string sku, int qty) => Reserve(sku, qty)
                .Tee(_ => held.Add(sku))
                .BindValue(_ => ClosedPricing.Lookup(sku))
                .Map(p => p.Price * qty)
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var line = $"{Line("SKU-00001", 4)}|{Line("SKU-00002", 5)}";
            var asText = Reserve("SKU-00001", 1).Map("held").Match(v => v, e => e.Code());
            var tagged = Reserve("SKU-00002", 5).MapError(e => $"stock:{e.Code()}").Match(_ => "ok", e => e);
            var both = Code(Reserve("SKU-00001", 1).Bind(_ => Reserve("SKU-00002", 5)));
            return $"line:{line} held:{string.Join(',', held)} as:{asText} tagged:{tagged} both:{both}";
        }),

        Scenario.Of("B08", "checkout, async: price, reserve, add VAT, charge, send the receipt", "checkout:ok:R-12.00|err:card.declined|err:qty.stock|err:sku.unknown started:2 rejected:sku.unknown quotes:ok:10.00|err:quote.manual cached:SKU-00001=10.00", async ct =>
        {
            var started = 0;
            var rejected = new List<string>();
            async Task<string> Checkout(string sku, string qty)
            {
                var priced = await new ClosedPricing().PlaceAsync(sku, qty, ct)
                    .Check(_ => Reserve(sku, int.Parse(qty, System.Globalization.CultureInfo.InvariantCulture)))
                    .Tee(_ => started++)
                    .Bind(NotZero)
                    .Map(total => total * 1.2m);
                var charged = await priced.CheckAsync(ChargeAsync);
                var receipt = await charged.MapAsync(ReceiptAsync);
                return await receipt.MatchAsync(r => Task.FromResult($"ok:{r}"), e => Task.FromResult(Err(e)));
            }

            Result<decimal, ShopError> NotZero(decimal total) => total > 0m ? total : new InvalidField("price", "zero");
            Result<decimal, ShopError> ByHandAbove500(decimal total) => total <= 500m ? total : new InvalidField("quote", "manual");

            // The quote API: big quotes go to a person; the rest are cached.
            var cached = new List<string>();
            Task<string> Quote(string sku, string qty) => new ClosedPricing().PlaceAsync(sku, qty, ct)
                .Bind(ByHandAbove500)
                .TeeAsync(async total => { await Task.Yield(); cached.Add($"{sku}={Catalog.Money(total)}"); })
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var outcomes = new List<string>();
            foreach (var (sku, qty) in new[] { ("SKU-00001", "4"), ("SKU-00001", "30"), ("SKU-00002", "5"), ("SKU-99999", "1") })
                outcomes.Add(await Checkout(sku, qty));
            // The price check: each quote the catalog rejects is logged.
            Task<string> PriceCheck(string sku) => new ClosedPricing().PlaceAsync(sku, "1", ct)
                .TeeErrorAsync(async e => { await Task.Yield(); rejected.Add(e.Code()); })
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var quotes = $"{await Quote("SKU-00001", "4")}|{await Quote("SKU-00002", "60")}";
            await PriceCheck("SKU-99999");
            return $"checkout:{string.Join('|', outcomes)} started:{started} rejected:{string.Join(',', rejected)} quotes:{quotes} cached:{string.Join(',', cached)}";
        }),

        Scenario.Of("B09", "a product page: a member price, the badge, and what was missed", "page:SKU-00001:9.00,in stock,ok|SKU-99999:0.00,unavailable,sku.unknown missed:sku.unknown", () =>
        {
            var missed = new List<string>();
            string Page(string sku)
            {
                var quote = new ClosedPricing().Place(sku, "4")
                    .Then(total => total >= 1m ? total : new InvalidField("price", "min"), total => total * 0.9m)
                    .TeeError(e => missed.Add(e.Code()));
                var price = Catalog.Money(quote.ReturnOrValue(_ => 0m));
                var badge = quote.DiscardError().Match(_ => "in stock", _ => "unavailable");
                return $"{sku}:{price},{badge},{Code(quote.DiscardValue())}";
            }

            return $"page:{Page("SKU-00001")}|{Page("SKU-99999")} missed:{string.Join(',', missed)}";
        }),

        Scenario.Of("B12", "basket totals over priced lines", "sum:40.00 until:sku.unknown fold:40.00|lines.sku.unknown+price.limit folduntil:sku.unknown reduce:40.00", () =>
        {
            var pricing = new ClosedPricing();
            Result<decimal, ShopError>[] good = [pricing.Place("SKU-00001", "4"), pricing.Place("SKU-00002", "3")];
            Result<decimal, ShopError>[] bad = [pricing.Place("SKU-00001", "4"), pricing.Place("SKU-99999", "1"), pricing.Place("SKU-00002", "200")];
            string S(Result<decimal, ShopError> r) => r.Match(Catalog.Money, e => e.Code());
            var sum = S(from totals in good.UnrollUntil() select totals.Sum());
            var until = bad.UnrollUntil().Match(_ => "ok", e => e.Code());
            var fold = $"{S(good.Fold(0m, Merge, (decimal a, decimal b) => a + b))}|{S(bad.Fold(0m, Merge, (decimal a, decimal b) => a + b))}";
            var foldUntil = S(bad.FoldUntil(0m, (decimal a, decimal b) => a + b));
            var reduce = S(good.Reduce(Merge, (decimal a, decimal b) => a + b));
            return $"sum:{sum} until:{until} fold:{fold} folduntil:{foldUntil} reduce:{reduce}";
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
