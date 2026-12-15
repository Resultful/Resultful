using System.Diagnostics;

namespace Resultful.Examples;

/// <summary>
/// The shop over HTTP, the same routes as #94's. 0.2 has no ASP.NET Core integration, so every route ends in a
/// hand-written Match that picks the status and builds the problem.
/// </summary>
public static class ShopApp
{
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        configure?.Invoke(builder);
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<QuoteStats>();

        var app = builder.Build();
        // The error side's single side effect: each rejected quote is counted.
        app.MapGet("/quote/{sku}", (string sku, string qty, QuoteStats stats) =>
            new OpenPricing().Place(sku, qty).TeeError(_ => stats.Reject()).Match(Results.Ok, errors => Problem(errors.First())));
        // One side effect in the pipeline: each priced quote feeds the stats; a failure skips the Tee.
        app.MapGet("/closed/quote/{sku}", async (string sku, string qty, QuoteStats stats, CancellationToken ct) =>
            (await new ClosedPricing().PlaceAsync(sku, qty, ct).Tee(stats.Record).ConfigureAwait(false)).Match(Results.Ok, Problem));
        app.MapGet("/stats", (QuoteStats stats) => Results.Ok(stats.Snapshot()));
        app.MapGet("/customers/{id}", (string id) => Customers.Find(id).Match(Results.Ok, Problem));
        app.MapPost("/orders", (OrderRequest request) => new ClosedPricing().Check(request).Match(
            Results.Ok,
            errors => Results.ValidationProblem(errors
                .GroupBy(e => e is InvalidField f ? f.Field : "sku")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()))));
        return app;
    }

    // The open style only has a code: the status comes from its prefix and the detail is the code itself.
    private static IResult Problem(string code) => Results.Problem(detail: code, statusCode: code switch
    {
        "sku.unknown" => StatusCodes.Status404NotFound,
        "price.limit" => StatusCodes.Status422UnprocessableEntity,
        _ when code.StartsWith("qty.", StringComparison.Ordinal) => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError,
    });

    private static IResult Problem(ShopError error) => Results.Problem(detail: error.Message, statusCode: error switch
    {
        SkuNotFound => StatusCodes.Status404NotFound,
        InvalidField => StatusCodes.Status400BadRequest,
        OverLimit => StatusCodes.Status422UnprocessableEntity,
        _ => throw new UnreachableException(),
    });

    private static IResult Problem(CustomerError error) => Results.Problem(detail: error.Message, statusCode: error switch
    {
        CustomerNotFound => StatusCodes.Status404NotFound,
        AccountError => StatusCodes.Status403Forbidden,
        _ => throw new UnreachableException(),
    });
}

public sealed record QuoteSnapshot(int Quoted, int Rejected, decimal RollingAverage);

/// <summary>Successful quotes so far and the average total of the last <see cref="Window"/> of them, and rejected quotes.</summary>
public sealed class QuoteStats
{
    public const int Window = 3;

    private readonly Lock _lock = new();
    private readonly Queue<decimal> _recent = new();
    private int _quoted;
    private int _rejected;

    public void Record(decimal total)
    {
        lock (_lock)
        {
            _quoted++;
            _recent.Enqueue(total);
            if (_recent.Count > Window) _recent.Dequeue();
        }
    }

    public void Reject()
    {
        lock (_lock)
            _rejected++;
    }

    public QuoteSnapshot Snapshot()
    {
        lock (_lock)
            return new QuoteSnapshot(_quoted, _rejected, _recent.Count == 0 ? 0m : decimal.Round(_recent.Average(), 2));
    }
}
