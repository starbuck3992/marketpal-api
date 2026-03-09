using MarketPal.Application;
using MarketPal.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? [];

    options.AddPolicy("Frontend", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                var host = new Uri(origin).Host;
                return host == "localhost" || allowedOrigins.Contains(origin);
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// OpenAPI always enabled — frontend uses the spec for JS model generation
app.MapOpenApi();
app.MapScalarApiReference();

app.UseCors("Frontend");

app.MapControllers();

app.MapGet("/health", () =>
        Results.Ok(new { status = "healthy", service = "marketpal-api", timestamp = DateTime.UtcNow }))
    .WithName("Health")
    .AllowAnonymous();

app.Run();
