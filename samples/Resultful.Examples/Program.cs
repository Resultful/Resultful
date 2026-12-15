using Resultful.Examples;

// A small shop on Resultful 0.2: quotes, orders and customers over HTTP. Reading order:
//   Catalog.cs        the products, the order form, the errors (ShopError) and the catalog's lookups
//   OpenPricing.cs    the quote chain with Result<T>: errors are strings
//   ClosedPricing.cs  the same chain with Result<T, ShopError>: errors are typed
//   Customers.cs      nested errors (CustomerError > AccountError)
//   ShopApp.cs        the HTTP routes, each mapping failures to statuses by hand; QuoteStats.cs, fed by Tee and TeeError
// tests/Resultful.Examples.Tests checks the routes; tests/Resultful.Regression pins 0.2's behaviour on this domain.

await ShopApp.Create(args).RunAsync().ConfigureAwait(false);
