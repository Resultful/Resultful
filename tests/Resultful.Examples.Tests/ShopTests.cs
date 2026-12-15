using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace Resultful.Examples.Tests;

// The baseline pinned: every scenario line in each style, and each route's status and body. A change in 0.2's
// behaviour, or a build against another package version, shows up here as a changed line or response.
public sealed class ShopTests
{
    public static TheoryData<PricingStyle, Scenario> Cases()
    {
        var cases = new TheoryData<PricingStyle, Scenario>();
        foreach (var style in Enum.GetValues<PricingStyle>())
        {
            foreach (var scenario in Scenarios.For(style))
                cases.Add(style, scenario);
        }

        return cases;
    }

    // One case per style and scenario: a failure names the scenario and shows its line.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Each_scenario_prints_its_expected_outcome(PricingStyle style, Scenario scenario)
    {
        _ = style;
        Assert.Equal(scenario.Expected, await Scenarios.RunAsync(scenario, TestContext.Current.CancellationToken));
    }

    // The printed lines are what diffs against #94's output: the same IDs, in the same order, for each style.
    [Fact]
    public async Task The_printed_lines_are_the_expected_lines()
    {
        foreach (var style in Enum.GetValues<PricingStyle>())
            Assert.Equal(Scenarios.Expected(style), await Scenarios.RunAsync(style, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_cancelled_token_stops_the_async_chain()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new OpenPricing().PlaceAsync("SKU-00001", "4", cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ClosedPricing().PlaceAsync("SKU-00001", "4", cts.Token));
    }

    public static TheoryData<string, string, HttpStatusCode, string> Routes => new()
    {
        { "GET", "/quote/SKU-00001?qty=4", HttpStatusCode.OK, "10.00" },
        { "GET", "/quote/SKU-99999?qty=4", HttpStatusCode.NotFound, Problem(404, "Not Found", "rfc9110#section-15.5.5", "sku.unknown") },
        { "GET", "/quote/SKU-00001?qty=x", HttpStatusCode.BadRequest, Problem(400, "Bad Request", "rfc9110#section-15.5.1", "qty.format") },
        { "GET", "/quote/SKU-00002?qty=200", HttpStatusCode.UnprocessableEntity, Problem(422, "Unprocessable Entity", "rfc4918#section-11.2", "price.limit") },
        { "GET", "/closed/quote/SKU-00001?qty=4", HttpStatusCode.OK, "10.00" },
        { "GET", "/closed/quote/SKU-99999?qty=4", HttpStatusCode.NotFound, Problem(404, "Not Found", "rfc9110#section-15.5.5", "SKU-99999 is not in the catalog") },
        { "GET", "/closed/quote/SKU-00001?qty=x", HttpStatusCode.BadRequest, Problem(400, "Bad Request", "rfc9110#section-15.5.1", "qty fails format") },
        { "GET", "/closed/quote/SKU-00002?qty=200", HttpStatusCode.UnprocessableEntity, Problem(422, "Unprocessable Entity", "rfc4918#section-11.2", "2000.00 is over the order limit") },
        { "GET", "/customers/C-1", HttpStatusCode.OK, """{"id":"C-1","name":"Ada"}""" },
        { "GET", "/customers/C-9", HttpStatusCode.NotFound, Problem(404, "Not Found", "rfc9110#section-15.5.5", "customer C-9 was not found") },
        { "GET", "/customers/C-2", HttpStatusCode.Forbidden, Problem(403, "Forbidden", "rfc9110#section-15.5.4", "customer C-2 is suspended") },
        { "GET", "/customers/C-3", HttpStatusCode.Forbidden, Problem(403, "Forbidden", "rfc9110#section-15.5.4", "customer C-3 has not verified their email") },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Each_route_answers_its_status_and_body(string method, string path, HttpStatusCode status, string body)
    {
        await using var app = await Start();
        var response = await Send(app, new HttpMethod(method), path);
        Assert.Equal((status, body), (response.Status, response.Text));
    }

    [Fact]
    public async Task An_order_answers_with_the_order_or_every_failure_by_field()
    {
        await using var app = await Start();

        var ok = await Send(app, HttpMethod.Post, "/orders", new OrderRequest("SKU-00001", "4", "fine"));
        Assert.Equal((HttpStatusCode.OK, """{"sku":"SKU-00001","qty":4,"total":10.00,"note":"fine"}"""), (ok.Status, ok.Text));

        var invalid = await Send(app, HttpMethod.Post, "/orders", new OrderRequest("SKU-99999", "x", new string('n', 41)));
        Assert.Equal(
            (HttpStatusCode.BadRequest, """{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"qty":["qty fails format"],"sku":["SKU-99999 is not in the catalog"],"note":["note fails length"]}}"""),
            (invalid.Status, invalid.Text));
    }

    [Fact]
    public async Task Quotes_feed_the_count_rejections_and_rolling_average()
    {
        await using var app = await Start();
        string[] quotes = ["SKU-00001?qty=4", "SKU-99999?qty=1", "SKU-00002?qty=2", "SKU-00001?qty=x", "SKU-00002?qty=3", "SKU-00001?qty=8"];
        foreach (var quote in quotes)
            _ = await Send(app, HttpMethod.Get, $"/closed/quote/{quote}");

        // The open route counts its rejections through TeeError; its successes don't feed the closed route's stats.
        foreach (var quote in new[] { "SKU-99999?qty=1", "SKU-00001?qty=0", "SKU-00001?qty=1" })
            _ = await Send(app, HttpMethod.Get, $"/quote/{quote}");

        // Four closed quotes succeed (10, 20, 30, 20); the average covers the last three. Two open quotes fail.
        var stats = await Send(app, HttpMethod.Get, "/stats");
        Assert.Equal((HttpStatusCode.OK, """{"quoted":4,"rejected":2,"rollingAverage":23.33}"""), (stats.Status, stats.Text));
    }

    private static string Problem(int status, string title, string anchor, string detail) =>
        new JsonObject
        {
            ["type"] = $"https://tools.ietf.org/html/{anchor}",
            ["title"] = title,
            ["status"] = status,
            ["detail"] = detail,
        }.ToJsonString();

    private static async Task<WebApplication> Start()
    {
        var app = ShopApp.Create([], b =>
        {
            b.WebHost.UseTestServer();
            b.Logging.ClearProviders();
        });
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }

    // The trace id differs per request: check it is there, then compare the rest whole.
    private static async Task<(HttpStatusCode Status, string Text)> Send(WebApplication app, HttpMethod method, string path, object? body = null)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative)) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (JsonNode.Parse(text) is JsonObject problem && problem.ContainsKey("status"))
        {
            Assert.False(string.IsNullOrEmpty(problem["traceId"]?.GetValue<string>()));
            problem.Remove("traceId");
            text = problem.ToJsonString();
        }

        return (response.StatusCode, text);
    }
}
