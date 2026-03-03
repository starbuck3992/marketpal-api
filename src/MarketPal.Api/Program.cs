using MarketPal.Application;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.SearchStocks;
using MarketPal.Infrastructure;
using MediatR;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors("Frontend");

// Test endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "marketpal-api",
    timestamp = DateTime.UtcNow
}))
.WithName("Health")
.AllowAnonymous();

// One-time import trigger — we'll secure this properly later
app.MapPost("/admin/import/profiles", async (ISender sender, CancellationToken ct) =>
{
    await sender.Send(new ImportBulkCompanyProfilesCommand(), ct);
    return Results.Ok(new { message = "Import completed" });
})
.WithName("ImportCompanyProfiles");

app.MapGet("/stocks/{ticker}", async (string ticker, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GetStockByTickerQuery(ticker), ct);
    return result is null ? Results.NotFound() : Results.Ok(result);
})
.WithName("GetStockByTicker")
.AllowAnonymous();

app.MapGet("/stocks/search", async (string query, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new SearchStocksQuery(query), ct);
    return Results.Ok(result);
})
.WithName("SearchStocks")
.AllowAnonymous();

app.Run();
