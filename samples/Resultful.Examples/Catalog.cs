using System.Diagnostics;
using System.Globalization;

namespace Resultful.Examples;

// What the shop sells and what it can refuse: the products, the order form, the errors and the catalog's lookups.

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
