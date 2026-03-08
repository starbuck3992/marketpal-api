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

app.MapControllers();

app.MapGet("/health", () =>
        Results.Ok(new { status = "healthy", service = "marketpal-api", timestamp = DateTime.UtcNow }))
    .WithName("Health")
    .AllowAnonymous();

app.Run();
