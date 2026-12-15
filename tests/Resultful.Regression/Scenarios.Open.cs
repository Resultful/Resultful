using Resultful.Examples;
using Resultful.LINQ;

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

        // 0.2 features the 0.3 shop doesn't use, in this style.
        Scenario.Of("B01", "query syntax over the chain", "linq:ok:10.00|err:sku.unknown", () =>
        {
            Result<decimal> Query(string sku, string qty)
            {
                var pricing = new OpenPricing();
                return from q in pricing.ParseQty(qty)
                       from line in pricing.ToLine(sku, q)
                       from total in pricing.Price(line)
                       select total;
            }

            return $"linq:{Show(Query("SKU-00001", "4"))}|{Show(Query("SKU-99999", "4"))}";
        }),

        Scenario.Of("B02", "Check adds a rule without changing the value", "check:ok:4|err:qty.max", () =>
        {
            Result<int> Capped(string qty) =>
                new OpenPricing().ParseQty(qty).Check(q => q <= 100 ? Result.Ok() : Result.Fail("qty.max"));
            return $"check:{Capped("4").Match(q => $"ok:{q}", Err)}|{Capped("500").Match(q => $"ok:{q}", Err)}";
        }),

        Scenario.Of("B03", "Unroll totals a cart and keeps every line's failure", "cart:ok:30.00|err:sku.unknown,price.limit", () =>
        {
            string Cart(params (string Sku, string Qty)[] lines) =>
                Show(from totals in lines.Select(l => new OpenPricing().Place(l.Sku, l.Qty)).Unroll() select totals.Sum());
            return $"cart:{Cart(("SKU-00001", "4"), ("SKU-00002", "2"))}|{Cart(("SKU-99999", "1"), ("SKU-00002", "200"))}";
        }),

        Scenario.Of("B06", "reserving stock: a VoidResult per line, combined", "each:ok,sku.unknown,qty.stock first:sku.unknown all:sku.unknown,qty.stock plus:qty.stock then:sku.unknown", () =>
        {
            VoidResult[] lines = [ReserveOpen("SKU-00001", 4), ReserveOpen("SKU-99999", 1), ReserveOpen("SKU-00002", 5)];
            var each = string.Join(',', lines.Select(Codes));
            var first = Codes(lines.ReduceUntil());
            var all = Codes(lines.Reduce());
            var plus = Codes(lines[0].Plus(lines[2]));
            var then = Codes(lines[0].Then(() => lines[1], () => lines[2]));
            return $"each:{each} first:{first} all:{all} plus:{plus} then:{then}";
        }),

        Scenario.Of("B07", "a reservation becomes the order line", "line:ok:10.00|err:qty.stock as:held tagged:stock:qty.stock both:qty.stock", () =>
        {
            string Line(string sku, int qty) => ReserveOpen(sku, qty)
                .BindValue(_ => OpenPricing.Lookup(sku))
                .Map(p => p.Price * qty)
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var asText = ReserveOpen("SKU-00001", 1).Map("held").Match(v => v, Err);
            var tagged = Codes(ReserveOpen("SKU-00002", 5).MapError(e => e.Select(code => $"stock:{code}")));
            var both = Codes(ReserveOpen("SKU-00001", 1).Bind(_ => ReserveOpen("SKU-00002", 5)));
            return $"line:{Line("SKU-00001", 4)}|{Line("SKU-00002", 5)} as:{asText} tagged:{tagged} both:{both}";
        }),

        Scenario.Of("B08", "checkout, async: price, add VAT, charge, send the receipt", "checkout:ok:R-12.00|err:card.declined|err:sku.unknown quoted:2 quotes:ok:10.00|err:quote.manual cached:SKU-00001=10.00 rejected:1", async ct =>
        {
            var quoted = 0;
            var rejected = 0;
            async Task<string> Checkout(string sku, string qty)
            {
                var priced = await new OpenPricing().PlaceAsync(sku, qty, ct)
                    .Tee(_ => quoted++)
                    .Check(total => total > 0m ? Result.Ok() : Result.Fail("price.zero"))
                    .Map(total => total * 1.2m);
                var charged = await priced.CheckAsync(ChargeOpenAsync);
                var receipt = await charged.MapAsync(ReceiptAsync);
                return await receipt.MatchAsync(r => Task.FromResult($"ok:{r}"), e => Task.FromResult(Err(e)));
            }

            // The quote API: big quotes go to a person; the rest are cached.
            var cached = new List<string>();
            Task<string> Quote(string sku, string qty) => new OpenPricing().PlaceAsync(sku, qty, ct)
                .Bind(total => total <= 500m ? total.Ok() : "quote.manual")
                .TeeAsync(async total => { await Task.Yield(); cached.Add($"{sku}={Catalog.Money(total)}"); })
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var outcomes = new List<string>();
            foreach (var (sku, qty) in new[] { ("SKU-00001", "4"), ("SKU-00001", "30"), ("SKU-99999", "1") })
                outcomes.Add(await Checkout(sku, qty));
            // The price check: each quote the catalog rejects is logged.
            Task<string> PriceCheck(string sku) => new OpenPricing().PlaceAsync(sku, "1", ct)
                .TeeErrorAsync(async _ => { await Task.Yield(); rejected++; })
                .Match(v => $"ok:{Catalog.Money(v)}", Err);

            var quotes = $"{await Quote("SKU-00001", "4")}|{await Quote("SKU-00002", "60")}";
            await PriceCheck("SKU-99999");
            return $"checkout:{string.Join('|', outcomes)} quoted:{quoted} quotes:{quotes} cached:{string.Join(',', cached)} rejected:{rejected}";
        }),

        Scenario.Of("B09", "a product page: a member price, the badge, and what was viewed", "page:SKU-00001:9.00,in stock,ok|SKU-99999:0.00,unavailable,sku.unknown viewed:SKU-00001", () =>
        {
            var viewed = new List<string>();
            string Page(string sku)
            {
                var quote = new OpenPricing().Place(sku, "4")
                    .Then(total => total >= 1m ? total.Ok() : "price.min", total => (total * 0.9m).Ok())
                    .Tee(_ => viewed.Add(sku));
                var price = Catalog.Money(quote.ReturnOrValue(_ => 0m));
                var badge = quote.DiscardError().Match(_ => "in stock", _ => "unavailable");
                return $"{sku}:{price},{badge},{Codes(quote.DiscardValue())}";
            }

            return $"page:{Page("SKU-00001")}|{Page("SKU-99999")} viewed:{string.Join(',', viewed)}";
        }),

        Scenario.Of("B12", "basket totals over priced lines", "sum:40.00 until:sku.unknown fold:40.00|sku.unknown,price.limit folduntil:sku.unknown reduce:40.00", () =>
        {
            var pricing = new OpenPricing();
            Result<decimal>[] good = [pricing.Place("SKU-00001", "4"), pricing.Place("SKU-00002", "3")];
            Result<decimal>[] bad = [pricing.Place("SKU-00001", "4"), pricing.Place("SKU-99999", "1"), pricing.Place("SKU-00002", "200")];
            string S(Result<decimal> r) => r.Match(Catalog.Money, e => string.Join(',', e));
            var sum = S(from totals in good.UnrollUntil() select totals.Sum());
            var until = bad.UnrollUntil().Match(_ => "ok", e => string.Join(',', e));
            var fold = $"{S(good.Fold(0m, (decimal a, decimal b) => a + b))}|{S(bad.Fold(0m, (decimal a, decimal b) => a + b))}";
            var foldUntil = S(bad.FoldUntil(0m, (decimal a, decimal b) => a + b));
            var reduce = S(good.Reduce((decimal a, decimal b) => a + b));
            return $"sum:{sum} until:{until} fold:{fold} folduntil:{foldUntil} reduce:{reduce}";
        }),

        Scenario.Of("N03", "reading the value of a failure", "n/a:no Value; ReturnOrFail throws the caller's InvalidOperationException", () =>
            ReadValue(() => new OpenPricing().Place("SKU-99999", "4").ReturnOrFail(e => new InvalidOperationException(string.Join(',', e))))),
    ];

    private static string OpenCheck(OrderRequest request) =>
        new OpenPricing().Check(request).Match(_ => "ok", e => $"errs:{string.Join(',', e)}");
}
