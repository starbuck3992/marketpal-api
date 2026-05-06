using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class BalanceSheetConfiguration : IEntityTypeConfiguration<BalanceSheet>
{
    public void Configure(EntityTypeBuilder<BalanceSheet> builder)
    {
        builder.ToTable("balance_sheets", "financials");

        builder.HasKey(e => e.Id);

        // ── Reporting metadata ───────────────────────────────────────────
        builder.Property(e => e.Period)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(e => e.ReportedCurrency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(e => e.Cik)
            .HasMaxLength(20);

        // SHA-256 hex (64 chars). Nullable so existing rows survive the migration
        // until the backfill command populates them.
        builder.Property(e => e.Hash)
            .HasMaxLength(64);

        // ── Unique constraint: one statement per stock/date/period ────────
        builder.HasIndex(e => new { e.StockId, e.FiscalYear, e.Period })
            .IsUnique();

        // ── Relationship ─────────────────────────────────────────────────
        builder.HasOne(e => e.Stock)
            .WithMany(s => s.BalanceSheets)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Current assets (24,2) ────────────────────────────────────────
        builder.Property(e => e.CashAndCashEquivalents).HasPrecision(24, 2);
        builder.Property(e => e.ShortTermInvestments).HasPrecision(24, 2);
        builder.Property(e => e.CashAndShortTermInvestments).HasPrecision(24, 2);
        builder.Property(e => e.NetReceivables).HasPrecision(24, 2);
        builder.Property(e => e.AccountsReceivables).HasPrecision(24, 2);
        builder.Property(e => e.OtherReceivables).HasPrecision(24, 2);
        builder.Property(e => e.Inventory).HasPrecision(24, 2);
        builder.Property(e => e.Prepaids).HasPrecision(24, 2);
        builder.Property(e => e.OtherCurrentAssets).HasPrecision(24, 2);
        builder.Property(e => e.TotalCurrentAssets).HasPrecision(24, 2);

        // ── Non-current assets (24,2) ────────────────────────────────────
        builder.Property(e => e.PropertyPlantEquipmentNet).HasPrecision(24, 2);
        builder.Property(e => e.Goodwill).HasPrecision(24, 2);
        builder.Property(e => e.IntangibleAssets).HasPrecision(24, 2);
        builder.Property(e => e.GoodwillAndIntangibleAssets).HasPrecision(24, 2);
        builder.Property(e => e.LongTermInvestments).HasPrecision(24, 2);
        builder.Property(e => e.TaxAssets).HasPrecision(24, 2);
        builder.Property(e => e.OtherNonCurrentAssets).HasPrecision(24, 2);
        builder.Property(e => e.TotalNonCurrentAssets).HasPrecision(24, 2);

        // ── Total assets (24,2) ──────────────────────────────────────────
        builder.Property(e => e.OtherAssets).HasPrecision(24, 2);
        builder.Property(e => e.TotalAssets).HasPrecision(24, 2);

        // ── Current liabilities (24,2) ───────────────────────────────────
        builder.Property(e => e.TotalPayables).HasPrecision(24, 2);
        builder.Property(e => e.AccountPayables).HasPrecision(24, 2);
        builder.Property(e => e.OtherPayables).HasPrecision(24, 2);
        builder.Property(e => e.AccruedExpenses).HasPrecision(24, 2);
        builder.Property(e => e.ShortTermDebt).HasPrecision(24, 2);
        builder.Property(e => e.CapitalLeaseObligationsCurrent).HasPrecision(24, 2);
        builder.Property(e => e.TaxPayables).HasPrecision(24, 2);
        builder.Property(e => e.DeferredRevenue).HasPrecision(24, 2);
        builder.Property(e => e.OtherCurrentLiabilities).HasPrecision(24, 2);
        builder.Property(e => e.TotalCurrentLiabilities).HasPrecision(24, 2);

        // ── Non-current liabilities (24,2) ───────────────────────────────
        builder.Property(e => e.LongTermDebt).HasPrecision(24, 2);
        builder.Property(e => e.CapitalLeaseObligationsNonCurrent).HasPrecision(24, 2);
        builder.Property(e => e.DeferredRevenueNonCurrent).HasPrecision(24, 2);
        builder.Property(e => e.DeferredTaxLiabilitiesNonCurrent).HasPrecision(24, 2);
        builder.Property(e => e.OtherNonCurrentLiabilities).HasPrecision(24, 2);
        builder.Property(e => e.TotalNonCurrentLiabilities).HasPrecision(24, 2);

        // ── Total liabilities (24,2) ─────────────────────────────────────
        builder.Property(e => e.OtherLiabilities).HasPrecision(24, 2);
        builder.Property(e => e.CapitalLeaseObligations).HasPrecision(24, 2);
        builder.Property(e => e.TotalLiabilities).HasPrecision(24, 2);

        // ── Stockholders' equity (24,2) ──────────────────────────────────
        builder.Property(e => e.TreasuryStock).HasPrecision(24, 2);
        builder.Property(e => e.PreferredStock).HasPrecision(24, 2);
        builder.Property(e => e.CommonStock).HasPrecision(24, 2);
        builder.Property(e => e.RetainedEarnings).HasPrecision(24, 2);
        builder.Property(e => e.AdditionalPaidInCapital).HasPrecision(24, 2);
        builder.Property(e => e.AccumulatedOtherComprehensiveIncomeLoss).HasPrecision(24, 2);
        builder.Property(e => e.OtherTotalStockholdersEquity).HasPrecision(24, 2);
        builder.Property(e => e.TotalStockholdersEquity).HasPrecision(24, 2);
        builder.Property(e => e.TotalEquity).HasPrecision(24, 2);
        builder.Property(e => e.MinorityInterest).HasPrecision(24, 2);
        builder.Property(e => e.TotalLiabilitiesAndTotalEquity).HasPrecision(24, 2);

        // ── Derived totals (24,2) ────────────────────────────────────────
        builder.Property(e => e.TotalInvestments).HasPrecision(24, 2);
        builder.Property(e => e.TotalDebt).HasPrecision(24, 2);
        builder.Property(e => e.NetDebt).HasPrecision(24, 2);
    }
}
