using MarketPal.Domain.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Reports;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("reports", "reports");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Type).IsRequired().HasMaxLength(50);

        // jsonb so we can store typed payloads per Type, query/index later if needed
        builder.Property(e => e.Content)
            .IsRequired()
            .HasColumnType("jsonb");

        // One report per user per watchlist per type per week
        builder.HasIndex(e => new { e.UserId, e.WatchlistId, e.Type, e.PeriodStart })
            .IsUnique();

        // Listing: most recent first per watchlist
        builder.HasIndex(e => new { e.WatchlistId, e.PeriodStart })
            .HasDatabaseName("IX_reports_WatchlistId_PeriodStart_desc");

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Watchlist)
            .WithMany()
            .HasForeignKey(e => e.WatchlistId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
