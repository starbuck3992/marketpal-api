using MarketPal.Application;
using MarketPal.Application.Common.Models;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;
using MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;
using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.SearchStocks;
using MarketPal.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        // if (builder.Environment.IsDevelopment()) // TODO use only in development later
        if (true)
        {
            // Allow any localhost port — convenient when running multiple apps simultaneously
            policy.SetIsOriginAllowed(origin => new Uri(origin).Host == "localhost")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// OpenAPI always enabled — frontend uses the spec for JS model generation
app.MapOpenApi();
app.MapScalarApiReference();

app.UseCors("Frontend");

app.MapGet("/health", () =>
        Results.Ok(new { status = "healthy", service = "marketpal-api", timestamp = DateTime.UtcNow }))
    .WithName("Health")
    .AllowAnonymous();

// One-time import trigger — will be secured with auth later
app.MapPost("/admin/import/profiles", async (ISender sender, CancellationToken ct) =>
{
    await sender.Send(new ImportBulkCompanyProfilesCommand(), ct);
    return Results.Ok();
})
.WithName("ImportCompanyProfiles");

app.MapGet("/stocks/search", async (string query, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new SearchStocksQuery(query), ct);
    return TypedResults.Ok(result);
})
.WithName("SearchStocks")
.AllowAnonymous();

app.MapGet("/stocks/{ticker}", async Task<Results<Ok<StockDetailDto>, NotFound>> (
    string ticker, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GetStockByTickerQuery(ticker), ct);
    return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
})
.WithName("GetStockByTicker")
.AllowAnonymous();

app.MapPost("/admin/import/income-statements", async (int year, string period, ISender sender, CancellationToken ct) =>
{
    await sender.Send(new ImportBulkIncomeStatementsCommand(year, period), ct);
    return Results.Ok();
})
.WithName("ImportIncomeStatements");

app.MapPost("/admin/import/balance-sheets", async (int year, string period, ISender sender, CancellationToken ct) =>
{
    await sender.Send(new ImportBulkBalanceSheetsCommand(year, period), ct);
    return Results.Ok();
})
.WithName("ImportBalanceSheets");

app.MapPost("/admin/import/cash-flow-statements", async (int year, string period, ISender sender, CancellationToken ct) =>
{
    await sender.Send(new ImportBulkCashFlowStatementsCommand(year, period), ct);
    return Results.Ok();
})
.WithName("ImportCashFlowStatements");

// ── Financial statements ────────────────────────────────────────────────

app.MapGet("/stocks/{ticker}/income-statements", async (string ticker, int? limit, string period, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GetIncomeStatementsQuery(ticker, limit ?? 4, period), ct);
    if (!result.StockFound) return Results.NotFound();
    if (!result.ValidPeriod) return Results.BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
    return Results.Ok(result.Data);
})
.WithName("GetIncomeStatements")
.AllowAnonymous();

app.MapGet("/stocks/{ticker}/balance-sheets", async (string ticker, int? limit, string period, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GetBalanceSheetsQuery(ticker, limit ?? 4, period), ct);
    if (!result.StockFound) return Results.NotFound();
    if (!result.ValidPeriod) return Results.BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
    return Results.Ok(result.Data);
})
.WithName("GetBalanceSheets")
.AllowAnonymous();

app.MapGet("/stocks/{ticker}/cash-flow-statements", async (string ticker, int? limit, string period, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GetCashFlowStatementsQuery(ticker, limit ?? 4, period), ct);
    if (!result.StockFound) return Results.NotFound();
    if (!result.ValidPeriod) return Results.BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
    return Results.Ok(result.Data);
})
.WithName("GetCashFlowStatements")
.AllowAnonymous();

app.Run();