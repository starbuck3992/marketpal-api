using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class SymbolChangeConfiguration : IEntityTypeConfiguration<SymbolChange>
{
    public void Configure(EntityTypeBuilder<SymbolChange> builder)
    {
        builder.ToTable("symbol_changes", "market");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.OldSymbol).IsRequired().HasMaxLength(20);
        builder.Property(e => e.NewSymbol).IsRequired().HasMaxLength(20);
        builder.Property(e => e.Name).HasMaxLength(256);

        // One row per rename event; import dedups on this pair.
        builder.HasIndex(e => new { e.OldSymbol, e.NewSymbol }).IsUnique();
        // Resolver builds old→new map; lookup by OldSymbol.
        builder.HasIndex(e => e.OldSymbol);
    }
}
