using System.Globalization;

namespace Resultful.Examples;

// The three-step chain (parse the quantity, find the line, price it) with Result<T>. Steps counts the steps that ran,
// so a scenario can see that a failure stops the chain.

/// <summary>
/// Result&lt;T&gt;: the error is a list of strings, so the shop's codes are the errors and the leaf's data is lost.
/// A bare string converts to a failure, but a value needs <c>.Ok()</c>.
/// </summary>
public sealed class OpenPricing
{
    public int Steps { get; private set; }

    public Result<int> ParseQty(string text)
    {
        Steps++;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var qty)) return "qty.format";
        return qty == 0 ? "qty.range" : qty.Ok();
    }

    public static Result<Product> Lookup(string sku) =>
        Catalog.Prices.TryGetValue(sku, out var price) ? new Product(sku, price).Ok() : "sku.unknown";

    public Result<Line> ToLine(string sku, int qty)
    {
        Steps++;
        return Lookup(sku).Map(p => new Line(p, qty));
    }

    public Result<decimal> Price(Line line)
    {
        Steps++;
        var total = line.Product.Price * line.Qty;
        return total > Catalog.Limit ? "price.limit" : total.Ok();
    }

    public Result<decimal> Place(string sku, string qty) => ParseQty(qty).Bind(q => ToLine(sku, q)).Bind(Price);

    public async Task<Result<Line>> ToLineAsync(string sku, int qty, CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return ToLine(sku, qty);
    }

    public async Task<Result<decimal>> PriceAsync(Line line, CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        return Price(line);
    }

    // 0.2's async overloads take no CancellationToken: every step closes over it.
    public Task<Result<decimal>> PlaceAsync(string sku, string qty, CancellationToken ct) =>
        ParseQty(qty).BindAsync(q => ToLineAsync(sku, q, ct)).BindAsync(l => PriceAsync(l, ct));

    /// <summary>The order form: Plus on Result&lt;T&gt; concatenates the string errors, so every failure is kept.</summary>
    public Result<Order> Check(OrderRequest request) =>
        ParseQty(request.Qty)
            .Plus(Lookup(request.Sku), Catalog.Note(request.Note).MapError(e => (IEnumerable<string>)[e.Code()]))
            .Map(t => new Order(t.Item2.Sku, t.Item1, t.Item2.Price * t.Item1, t.Item3));
}
