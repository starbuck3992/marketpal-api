using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class IncomeStatementConfiguration : IEntityTypeConfiguration<IncomeStatement>
{
    public void Configure(EntityTypeBuilder<IncomeStatement> builder)
    {
        builder.ToTable("income_statements", "financials");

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
            .WithMany(s => s.IncomeStatements)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Revenue & costs (24,2) ───────────────────────────────────────
        builder.Property(e => e.Revenue).HasPrecision(24, 2);
        builder.Property(e => e.CostOfRevenue).HasPrecision(24, 2);
        builder.Property(e => e.GrossProfit).HasPrecision(24, 2);

        // ── Operating expenses (24,2) ────────────────────────────────────
        builder.Property(e => e.ResearchAndDevelopmentExpenses).HasPrecision(24, 2);
        builder.Property(e => e.GeneralAndAdministrativeExpenses).HasPrecision(24, 2);
        builder.Property(e => e.SellingAndMarketingExpenses).HasPrecision(24, 2);
        builder.Property(e => e.SellingGeneralAndAdministrativeExpenses).HasPrecision(24, 2);
        builder.Property(e => e.OtherExpenses).HasPrecision(24, 2);
        builder.Property(e => e.OperatingExpenses).HasPrecision(24, 2);
        builder.Property(e => e.CostAndExpenses).HasPrecision(24, 2);

        // ── Interest (24,2) ──────────────────────────────────────────────
        builder.Property(e => e.NetInterestIncome).HasPrecision(24, 2);
        builder.Property(e => e.InterestIncome).HasPrecision(24, 2);
        builder.Property(e => e.InterestExpense).HasPrecision(24, 2);

        // ── Earnings metrics (24,2) ──────────────────────────────────────
        builder.Property(e => e.DepreciationAndAmortization).HasPrecision(24, 2);
        builder.Property(e => e.Ebitda).HasPrecision(24, 2);
        builder.Property(e => e.Ebit).HasPrecision(24, 2);

        // ── Operating & non-operating income (24,2) ──────────────────────
        builder.Property(e => e.NonOperatingIncomeExcludingInterest).HasPrecision(24, 2);
        builder.Property(e => e.OperatingIncome).HasPrecision(24, 2);
        builder.Property(e => e.TotalOtherIncomeExpensesNet).HasPrecision(24, 2);

        // ── Tax & net income (24,2) ──────────────────────────────────────
        builder.Property(e => e.IncomeBeforeTax).HasPrecision(24, 2);
        builder.Property(e => e.IncomeTaxExpense).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeFromContinuingOperations).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeFromDiscontinuedOperations).HasPrecision(24, 2);
        builder.Property(e => e.OtherAdjustmentsToNetIncome).HasPrecision(24, 2);
        builder.Property(e => e.NetIncome).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeDeductions).HasPrecision(24, 2);
        builder.Property(e => e.BottomLineNetIncome).HasPrecision(24, 2);

        // ── Per-share data (18,6 for precision) ──────────────────────────
        builder.Property(e => e.Eps).HasPrecision(18, 6);
        builder.Property(e => e.EpsDiluted).HasPrecision(18, 6);

        // ── Share counts (24,0 — whole numbers, very large) ──────────────
        builder.Property(e => e.WeightedAverageShsOut).HasPrecision(24, 0);
        builder.Property(e => e.WeightedAverageShsOutDil).HasPrecision(24, 0);
    }
}
