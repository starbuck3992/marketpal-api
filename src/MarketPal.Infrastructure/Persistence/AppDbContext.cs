using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    
    // Market schema
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockQuote> StockQuotes => Set<StockQuote>();
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}