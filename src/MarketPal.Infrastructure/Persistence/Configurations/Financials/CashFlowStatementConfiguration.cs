using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class CashFlowStatementConfiguration : IEntityTypeConfiguration<CashFlowStatement>
{
    public void Configure(EntityTypeBuilder<CashFlowStatement> builder)
    {
        builder.ToTable("cash_flow_statements", "financials");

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
            .WithMany(s => s.CashFlowStatements)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Operating activities (24,2) ──────────────────────────────────
        builder.Property(e => e.NetIncome).HasPrecision(24, 2);
        builder.Property(e => e.DepreciationAndAmortization).HasPrecision(24, 2);
        builder.Property(e => e.DeferredIncomeTax).HasPrecision(24, 2);
        builder.Property(e => e.StockBasedCompensation).HasPrecision(24, 2);
        builder.Property(e => e.ChangeInWorkingCapital).HasPrecision(24, 2);
        builder.Property(e => e.AccountsReceivables).HasPrecision(24, 2);
        builder.Property(e => e.Inventory).HasPrecision(24, 2);
        builder.Property(e => e.AccountsPayables).HasPrecision(24, 2);
        builder.Property(e => e.OtherWorkingCapital).HasPrecision(24, 2);
        builder.Property(e => e.OtherNonCashItems).HasPrecision(24, 2);
        builder.Property(e => e.NetCashProvidedByOperatingActivities).HasPrecision(24, 2);

        // ── Investing activities (24,2) ──────────────────────────────────
        builder.Property(e => e.InvestmentsInPropertyPlantAndEquipment).HasPrecision(24, 2);
        builder.Property(e => e.AcquisitionsNet).HasPrecision(24, 2);
        builder.Property(e => e.PurchasesOfInvestments).HasPrecision(24, 2);
        builder.Property(e => e.SalesMaturitiesOfInvestments).HasPrecision(24, 2);
        builder.Property(e => e.OtherInvestingActivities).HasPrecision(24, 2);
        builder.Property(e => e.NetCashProvidedByInvestingActivities).HasPrecision(24, 2);

        // ── Financing activities (24,2) ──────────────────────────────────
        builder.Property(e => e.NetDebtIssuance).HasPrecision(24, 2);
        builder.Property(e => e.LongTermNetDebtIssuance).HasPrecision(24, 2);
        builder.Property(e => e.ShortTermNetDebtIssuance).HasPrecision(24, 2);
        builder.Property(e => e.NetStockIssuance).HasPrecision(24, 2);
        builder.Property(e => e.NetCommonStockIssuance).HasPrecision(24, 2);
        builder.Property(e => e.CommonStockIssuance).HasPrecision(24, 2);
        builder.Property(e => e.CommonStockRepurchased).HasPrecision(24, 2);
        builder.Property(e => e.NetPreferredStockIssuance).HasPrecision(24, 2);
        builder.Property(e => e.NetDividendsPaid).HasPrecision(24, 2);
        builder.Property(e => e.CommonDividendsPaid).HasPrecision(24, 2);
        builder.Property(e => e.PreferredDividendsPaid).HasPrecision(24, 2);
        builder.Property(e => e.OtherFinancingActivities).HasPrecision(24, 2);
        builder.Property(e => e.NetCashProvidedByFinancingActivities).HasPrecision(24, 2);

        // ── Cash summary (24,2) ──────────────────────────────────────────
        builder.Property(e => e.EffectOfForexChangesOnCash).HasPrecision(24, 2);
        builder.Property(e => e.NetChangeInCash).HasPrecision(24, 2);
        builder.Property(e => e.CashAtEndOfPeriod).HasPrecision(24, 2);
        builder.Property(e => e.CashAtBeginningOfPeriod).HasPrecision(24, 2);
        builder.Property(e => e.OperatingCashFlow).HasPrecision(24, 2);
        builder.Property(e => e.CapitalExpenditure).HasPrecision(24, 2);
        builder.Property(e => e.FreeCashFlow).HasPrecision(24, 2);
        builder.Property(e => e.IncomeTaxesPaid).HasPrecision(24, 2);
        builder.Property(e => e.InterestPaid).HasPrecision(24, 2);
    }
}
