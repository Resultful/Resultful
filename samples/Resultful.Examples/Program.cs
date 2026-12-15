using Resultful.Examples;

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
