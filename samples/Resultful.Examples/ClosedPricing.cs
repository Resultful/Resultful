using System.Globalization;

namespace Resultful.Examples;

// The same chain as OpenPricing with Result<T, ShopError>. 0.3's third style, a generated [ResultShape], has no 0.2
// equivalent.

/// <summary>Result&lt;T, ShopError&gt;: the signatures name the error, and the leaves convert on return.</summary>
public sealed class ClosedPricing
{
    public int Steps { get; private set; }

    public Result<int, ShopError> ParseQty(string text)
    {
        Steps++;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var qty)) return new InvalidField("qty", "format");
        return qty == 0 ? new InvalidField("qty", "range") : qty;
    }

    public static Result<Product, ShopError> Lookup(string sku) =>
        Catalog.Prices.TryGetValue(sku, out var price) ? new Product(sku, price) : new SkuNotFound(sku);

    public Result<Line, ShopError> ToLine(string sku, int qty)
    {
        Steps++;
        return Lookup(sku).Map(p => new Line(p, qty));
    }

    public Result<decimal, ShopError> Price(Line line)
    {
        Steps++;
        var total = line.Product.Price * line.Qty;
        return total > Catalog.Limit ? new OverLimit(total) : total;
    }

    public Result<decimal, ShopError> Place(string sku, string qty) => ParseQty(qty).Bind(q => ToLine(sku, q)).Bind(Price);

    public async Task<Result<Line, ShopError>> ToLineAsync(string sku, int qty, CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return ToLine(sku, qty);
    }

    public async Task<Result<decimal, ShopError>> PriceAsync(Line line, CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return Price(line);
    }

    public Task<Result<decimal, ShopError>> PlaceAsync(string sku, string qty, CancellationToken ct) =>
        ParseQty(qty).BindAsync(q => ToLineAsync(sku, q, ct)).BindAsync(l => PriceAsync(l, ct));

    /// <summary>
    /// The order form: 0.2 has no Validation, so each check is widened to a list of errors and Plus merges them.
    /// </summary>
    public Result<Order, IReadOnlyList<ShopError>> Check(OrderRequest request) =>
        All(ParseQty(request.Qty))
            .Plus(All(Lookup(request.Sku)), All(Catalog.Note(request.Note)), (a, b) => [.. a, .. b])
            .Map(t => new Order(t.Item2.Sku, t.Item1, t.Item2.Price * t.Item1, t.Item3));

    private static Result<T, IReadOnlyList<ShopError>> All<T>(Result<T, ShopError> result) =>
        result.MapError<IReadOnlyList<ShopError>>(e => [e]);
}
