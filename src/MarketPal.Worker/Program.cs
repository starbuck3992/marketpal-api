using MarketPal.Application;
using MarketPal.Infrastructure;
using MarketPal.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<JobRunner>();

var host = builder.Build();
host.Run();
