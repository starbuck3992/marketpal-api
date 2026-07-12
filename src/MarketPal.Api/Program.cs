using System.Text;
using MarketPal.Api.Auth;
using MarketPal.Api.Binders;
using MarketPal.Api.Conventions;
using MarketPal.Api.Middleware;
using MarketPal.Application;
using MarketPal.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Error + performance monitoring. Reads the "Sentry" config section (DSN comes from the
// Sentry__Dsn secret per environment). With no DSN configured the SDK is a no-op, so local
// dev and any environment without the secret run unaffected.
builder.WebHost.UseSentry();

builder.Services.AddControllers(options =>
{
    options.ModelBinderProviders.Insert(0, new CommaSeparatedArrayModelBinderProvider());
    // Declare JSON as the response content type for every endpoint so the OpenAPI/Scalar spec
    // (also consumed by the FE for model generation) shows a single, correct media type. Per-action
    // [ProducesResponseType(typeof(T), ...)] attributes then surface the actual response models.
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.ProducesAttribute("application/json"));

    // Controllers marked [DevelopmentOnly] (e.g. TestController) are mapped only in Development.
    options.Conventions.Add(new DevelopmentOnlyControllerConvention(builder.Environment.IsDevelopment()));
});
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue("token", out var token))
                    context.Token = token;
                return Task.CompletedTask;
            },
            // Reject orphaned tokens (sub no longer maps to a user) and enrich the principal with
            // email/username so Sentry's user tag shows them. See JwtUserEnrichment.
            OnTokenValidated = JwtUserEnrichment.OnTokenValidated
        };
    });

builder.Services.AddAuthorization();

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
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Basic auth gate for API docs
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    if (path.StartsWith("/scalar", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/openapi", StringComparison.OrdinalIgnoreCase))
    {
        var authHeader = context.Request.Headers.Authorization.ToString();
        if (!authHeader.StartsWith("Basic "))
        {
            context.Response.Headers["WWW-Authenticate"] = "Basic realm=\"API Docs\"";
            context.Response.StatusCode = 401;
            return;
        }

        var credentials = Encoding.UTF8.GetString(Convert.FromBase64String(authHeader["Basic ".Length..]));
        var parts = credentials.Split(':', 2);
        var expectedUser = app.Configuration["Scalar:Username"] ?? "admin";
        var expectedPass = app.Configuration["Scalar:Password"] ?? "admin";

        if (parts.Length != 2 || parts[0] != expectedUser || parts[1] != expectedPass)
        {
            context.Response.Headers["WWW-Authenticate"] = "Basic realm=\"API Docs\"";
            context.Response.StatusCode = 401;
            return;
        }
    }

    await next();
});

// OpenAPI always enabled — frontend uses the spec for JS model generation
app.MapOpenApi();
app.MapScalarApiReference();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

// Records a usage_events row per served API request (after auth so the user is known).
app.UseMiddleware<UsageLoggingMiddleware>();

app.MapControllers();

app.MapGet("/health", () =>
        Results.Ok(new { status = "healthy", service = "marketpal-api", timestamp = DateTime.UtcNow }))
    .WithName("Health")
    .AllowAnonymous();

app.MapGet("/exception-test", () => { throw new Exception("Sentry test exception"); });

app.Run();
