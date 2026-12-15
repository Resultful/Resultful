using Resultful.Examples;

// The 0.2 baseline of #94's shop. Reading order:
//   Catalog.cs        the products, the order form, the errors (ShopError) and the catalog's lookups
//   OpenPricing.cs    the quote chain with Result<T>: errors are strings
//   ClosedPricing.cs  the same chain with Result<T, ShopError>: errors are typed
//   Customers.cs      nested errors (CustomerError > AccountError)
//   ShopApp.cs        the HTTP routes, each mapping failures to statuses by hand; QuoteStats.cs, fed by Tee and TeeError
//   Scenarios*.cs     one line per scenario, per style, with the expected outcome next to its code

// `dotnet run -- scenarios` prints which Resultful build ran and every scenario line per style; anything else serves the shop.
if (args is ["scenarios", ..])
{
    Console.WriteLine(Scenarios.Build());
    foreach (var style in Enum.GetValues<PricingStyle>())
    {
        foreach (var line in await Scenarios.RunAsync(style).ConfigureAwait(false))
            Console.WriteLine($"{style} {line}");
    }

    return 0;
}

await ShopApp.Create(args).RunAsync().ConfigureAwait(false);
return 0;
