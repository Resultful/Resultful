using Resultful.Examples;
using Resultful.LINQ;

namespace Resultful.Regression;

// After the quote: reserve the stock, take the payment, ship. Reserving and paying succeed or fail with nothing to
// return, so they are VoidResults; the payment provider and the courier are async.
public static partial class Scenarios
{
    private static IEnumerable<Scenario> Fulfilment =>
    [
        Scenario.Of("B10", "ship after payment: async VoidResults chained", "ship:shipped:T-SKU-00001|err:card.declined|err:courier.down steps:charge,ship,charge,charge,ship", async _ =>
        {
            var steps = new List<string>();
            async Task<VoidResult<ShopError>> Charge(decimal total) { steps.Add("charge"); return await ChargeAsync(total); }
            async Task<VoidResult<ShopError>> Ship(string sku) { await Task.Yield(); steps.Add("ship"); return sku == "SKU-00002" ? new InvalidField("courier", "down") : Result.Ok<ShopError>(); }

            Task<string> Fulfil(string sku, decimal total) => Charge(total)
                .BindAsync(_ => Ship(sku))
                .Map(_ => $"T-{sku}")
                .Match(t => $"shipped:{t}", e => $"err:{e.Code()}");

            var shipped = new[] { await Fulfil("SKU-00001", 10m), await Fulfil("SKU-00001", 75m), await Fulfil("SKU-00002", 10m) };
            return $"ship:{string.Join('|', shipped)} steps:{string.Join(',', steps)}";
        }),

        Scenario.Of("B11", "the order's steps in sequence, async: SequenceAsync, ThenAsync, CheckAsync", "seq:ok|card.declined then:ok:SKU-00001 check:err:qty.stock open:ok|card.declined", async _ =>
        {
            var seq = $"{Code(await Result.SequenceAsync(() => Task.FromResult(Reserve("SKU-00001", 1)), () => ChargeAsync(10m)))}" +
                $"|{Code(await Result.SequenceAsync(() => ChargeAsync(75m), () => Task.FromResult(Reserve("SKU-00001", 1))))}";
            var then = await Reserve("SKU-00001", 1)
                .ThenAsync(() => Task.FromResult(ClosedPricing.Lookup("SKU-00001")))
                .Match(p => $"ok:{p.Sku}", e => $"err:{e.Code()}");
            var check = await ClosedPricing.Lookup("SKU-00002")
                .CheckAsync(p => Task.FromResult(Reserve(p.Sku, 5)))
                .Match(p => $"ok:{p.Sku}", e => $"err:{e.Code()}");
            var open = $"{Codes(await Result.Ok().ThenAsync(() => ChargeOpenAsync(10m)))}|{Codes(await Task.FromResult(Result.Ok()).ThenAsync(() => ChargeOpenAsync(75m)))}";
            return $"seq:{seq} then:{then} check:{check} open:{open}";
        }),

        // Discounts and loyalty points are Options: there is a value or there isn't, and no error to report.
        Scenario.Of("B13", "a discount code and loyalty points", "off:4.00|0.00 fallback:0.10 vouchers:1|none both:0.10+120 points:130|10 codes:none|0.10 linq:12.00 percent:10.00 nullable:none|7", () =>
        {
            var save10 = Catalog.Discount("SAVE10");
            var nope = Catalog.Discount("NOPE");
            var off = $"{Catalog.Money(save10.Map(rate => 40m * rate).Or(0m))}|{Catalog.Money(nope.Map(rate => 40m * rate).Or(0m))}";
            var fallback = Catalog.Money(nope.Or(save10).Or(0m));
            string VouchersFor(string id) => Points(id).Bind(Vouchers).Match(v => $"{v}", _ => "none");
            var vouchers = $"{VouchersFor("C-1")}|{VouchersFor("C-2")}";
            var both = save10.Plus(Points("C-1")).Match(t => $"{Catalog.Money(t.Item1)}+{t.Item2}", _ => "none");
            var points = $"{Points("C-1").Fold(10, (welcome, p) => welcome + p)}|{Points("C-2").Fold(10, (welcome, p) => welcome + p)}";
            // Unroll is all or nothing, like Unroll over Results: one unknown code gives None. Values keeps the codes that exist.
            var rates = DiscountCodes.Select(Catalog.Discount).ToArray();
            var codes = $"{rates.Unroll().Match(found => string.Join('+', found.Select(Catalog.Money)), _ => "none")}|{string.Join('+', rates.Values().Select(Catalog.Money))}";
            var linq = (from rate in save10 from p in Points("C-1") select p * rate).Match(Catalog.Money, _ => "none");
            var percent = (from rate in save10 select rate * 100m).Match(Catalog.Money, _ => "none");
            int? noReferrals = null, referrals = 7;
            var nullable = $"{noReferrals.ToOption().Match(n => $"{n}", _ => "none")}|{referrals.ToOption().Match(n => $"{n}", _ => "none")}";
            return $"off:{off} fallback:{fallback} vouchers:{vouchers} both:{both} points:{points} codes:{codes} linq:{linq} percent:{percent} nullable:{nullable}";
        }),
    ];

    // Stock on hand: reserving more than there is fails.
    private static readonly Dictionary<string, int> OnHand = new(StringComparer.Ordinal) { ["SKU-00001"] = 100, ["SKU-00002"] = 3 };

    private static VoidResult<ShopError> Reserve(string sku, int qty) =>
        !OnHand.TryGetValue(sku, out var have) ? new SkuNotFound(sku)
        : qty > have ? new InvalidField("qty", "stock")
        : Result.Ok<ShopError>();

    private static VoidResult ReserveOpen(string sku, int qty) => Reserve(sku, qty).MapError(e => [e.Code()]);

    // The payment provider declines anything over 50.
    private static async Task<VoidResult<ShopError>> ChargeAsync(decimal total)
    {
        await Task.Yield();
        return total > 50m ? new InvalidField("card", "declined") : Result.Ok<ShopError>();
    }

    private static async Task<VoidResult> ChargeOpenAsync(decimal total) => (await ChargeAsync(total)).MapError(e => [e.Code()]);

    // The receipt service returns the receipt's number.
    private static async Task<string> ReceiptAsync(decimal total)
    {
        await Task.Yield();
        return $"R-{Catalog.Money(total)}";
    }

    // C-1 has 120 loyalty points; nobody else has any. Every 100 points is a voucher.
    private static Option<int> Points(string customerId) => customerId == "C-1" ? 120.Some() : Option<int>.None;

    private static Option<int> Vouchers(int points) => points >= 100 ? (points / 100).Some() : Option<int>.None;

    private static ShopError Merge(ShopError a, ShopError b) =>
        new InvalidField("lines", $"{(a is InvalidField { Field: "lines" } f ? f.Rule : a.Code())}+{b.Code()}");

    private static string Code(VoidResult<ShopError> r) => r.Match(_ => "ok", e => e.Code());

    private static string Codes(VoidResult r) => r.Match(_ => "ok", e => string.Join(',', e));
}
