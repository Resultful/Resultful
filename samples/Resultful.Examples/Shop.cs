using System.Diagnostics;
using System.Globalization;

namespace Resultful.Examples;

// The 0.2 baseline of the shop that stack B's samples/Resultful.Shop (#94) builds on 0.3: the same catalog, errors,
// customers and three-step chain (parse the quantity, find the line, price it), written with only what 0.2 ships.
// Two styles: Result<T> (errors are strings) and Result<T, ShopError> (a typed error). 0.3's [ResultShape] style has
// no 0.2 equivalent.

public sealed record Product(string Sku, decimal Price);

public sealed record Line(Product Product, int Qty);

public sealed record OrderRequest(string Sku, string Qty, string Note);

public sealed record Order(string Sku, int Qty, decimal Total, string Note);

/// <summary>Everything the shop can refuse. A plain abstract record: 0.2 has no closed hierarchies, so every switch over it needs a discard arm.</summary>
public abstract record ShopError(string Message);

public sealed record SkuNotFound(string Sku) : ShopError($"{Sku} is not in the catalog");

public sealed record InvalidField(string Field, string Rule) : ShopError($"{Field} fails {Rule}");

public sealed record OverLimit(decimal Total) : ShopError($"{Catalog.Money(Total)} is over the order limit");

public static class Catalog
{
    public const decimal Limit = 1000m;

    public const int MaxNote = 40;

    public static readonly IReadOnlyDictionary<string, decimal> Prices = new Dictionary<string, decimal>
    {
        ["SKU-00001"] = 2.50m,
        ["SKU-00002"] = 10.00m,
    };

    public static readonly IReadOnlyDictionary<string, decimal> Discounts = new Dictionary<string, decimal>
    {
        ["SAVE10"] = 0.10m,
    };

    public static string Money(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>A stable code per leaf. The compiler can't see that the hierarchy is closed, hence the discard arm.</summary>
    public static string Code(this ShopError error) => error switch
    {
        SkuNotFound => "sku.unknown",
        InvalidField f => $"{f.Field}.{f.Rule}",
        OverLimit => "price.limit",
        _ => throw new UnreachableException($"unknown shop error {error.GetType().Name}"),
    };

    public static Option<decimal> Discount(string code) =>
        Discounts.TryGetValue(code, out var rate) ? rate.Some() : Option<decimal>.None;

    public static Result<string, ShopError> Note(string note) =>
        note.Length > MaxNote ? new InvalidField("note", "length") : note;
}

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

public sealed record Customer(string Id, string Name);

/// <summary>Customer errors, with account errors as a group inside them: plain records again, so nothing is checked.</summary>
public abstract record CustomerError(string Message);

public sealed record CustomerNotFound(string Id) : CustomerError($"customer {Id} was not found");

public abstract record AccountError(string Message) : CustomerError(Message);

public sealed record Suspended(string Id) : AccountError($"customer {Id} is suspended");

public sealed record Unverified(string Id) : AccountError($"customer {Id} has not verified their email");

public static class Customers
{
    private sealed record Account(string Name, bool Suspended, bool Verified);

    private static readonly Dictionary<string, Account> Known = new()
    {
        ["C-1"] = new("Ada", Suspended: false, Verified: true),
        ["C-2"] = new("Bea", Suspended: true, Verified: true),
        ["C-3"] = new("Cal", Suspended: false, Verified: false),
    };

    public static Result<Customer, CustomerError> Find(string id)
    {
        if (!Known.TryGetValue(id, out var known)) return new CustomerNotFound(id);
        if (known.Suspended) return new Suspended(id);
        if (!known.Verified) return new Unverified(id);
        return new Customer(id, known.Name);
    }

    /// <summary>Match, then a switch over the error and the inner group: each level needs its own discard arm.</summary>
    public static string Describe(Result<Customer, CustomerError> result) => result.Match(
        c => $"ok:{c.Name}",
        e => e switch
        {
            CustomerNotFound n => $"missing:{n.Id}",
            AccountError a => a switch
            {
                Suspended s => $"suspended:{s.Id}",
                Unverified u => $"unverified:{u.Id}",
                _ => throw new UnreachableException(),
            },
            _ => throw new UnreachableException(),
        });
}
