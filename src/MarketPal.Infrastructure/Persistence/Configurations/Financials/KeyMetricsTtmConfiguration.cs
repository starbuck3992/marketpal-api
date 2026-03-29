using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class KeyMetricsTtmConfiguration : IEntityTypeConfiguration<KeyMetricsTtm>
{
    public void Configure(EntityTypeBuilder<KeyMetricsTtm> builder)
    {
        builder.ToTable("key_metrics_ttm", "financials");

        builder.HasKey(e => e.Id);

        // ── Unique constraint: one TTM record per stock ────────────────
        builder.HasIndex(e => e.StockId).IsUnique();

        // ── Relationship ───────────────────────────────────────────────
        builder.HasOne(e => e.Stock)
            .WithOne(s => s.KeyMetricsTtm)
            .HasForeignKey<KeyMetricsTtm>(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Enterprise value & multiples ───────────────────────────────
        builder.Property(e => e.MarketCap).HasPrecision(24, 2);
        builder.Property(e => e.EnterpriseValue).HasPrecision(24, 2);
        builder.Property(e => e.EvToSales).HasPrecision(18, 6);
        builder.Property(e => e.EvToOperatingCashFlow).HasPrecision(18, 6);
        builder.Property(e => e.EvToFreeCashFlow).HasPrecision(18, 6);
        builder.Property(e => e.EvToEbitda).HasPrecision(18, 6);
        builder.Property(e => e.NetDebtToEbitda).HasPrecision(18, 6);

        // ── Liquidity & quality ────────────────────────────────────────
        builder.Property(e => e.CurrentRatio).HasPrecision(18, 6);
        builder.Property(e => e.IncomeQuality).HasPrecision(18, 6);

        // ── Graham metrics (18,4) ──────────────────────────────────────
        builder.Property(e => e.GrahamNumber).HasPrecision(18, 4);
        builder.Property(e => e.GrahamNetNet).HasPrecision(18, 4);

        // ── Tax & interest burden ──────────────────────────────────────
        builder.Property(e => e.TaxBurden).HasPrecision(18, 6);
        builder.Property(e => e.InterestBurden).HasPrecision(18, 6);

        // ── Capital (24,2) ─────────────────────────────────────────────
        builder.Property(e => e.WorkingCapital).HasPrecision(24, 2);
        builder.Property(e => e.InvestedCapital).HasPrecision(24, 2);

        // ── Returns (18,6) ─────────────────────────────────────────────
        builder.Property(e => e.ReturnOnAssets).HasPrecision(18, 6);
        builder.Property(e => e.OperatingReturnOnAssets).HasPrecision(18, 6);
        builder.Property(e => e.ReturnOnTangibleAssets).HasPrecision(18, 6);
        builder.Property(e => e.ReturnOnEquity).HasPrecision(18, 6);
        builder.Property(e => e.ReturnOnInvestedCapital).HasPrecision(18, 6);
        builder.Property(e => e.ReturnOnCapitalEmployed).HasPrecision(18, 6);

        // ── Yields (18,6) ──────────────────────────────────────────────
        builder.Property(e => e.EarningsYield).HasPrecision(18, 6);
        builder.Property(e => e.FreeCashFlowYield).HasPrecision(18, 6);

        // ── Capex ratios (18,6) ────────────────────────────────────────
        builder.Property(e => e.CapexToOperatingCashFlow).HasPrecision(18, 6);
        builder.Property(e => e.CapexToDepreciation).HasPrecision(18, 6);
        builder.Property(e => e.CapexToRevenue).HasPrecision(18, 6);

        // ── Revenue ratios (18,6) ──────────────────────────────────────
        builder.Property(e => e.SgaToRevenue).HasPrecision(18, 6);
        builder.Property(e => e.RndToRevenue).HasPrecision(18, 6);
        builder.Property(e => e.StockBasedCompensationToRevenue).HasPrecision(18, 6);
        builder.Property(e => e.IntangiblesToTotalAssets).HasPrecision(18, 6);

        // ── Averages (24,2) ────────────────────────────────────────────
        builder.Property(e => e.AverageReceivables).HasPrecision(24, 2);
        builder.Property(e => e.AveragePayables).HasPrecision(24, 2);
        builder.Property(e => e.AverageInventory).HasPrecision(24, 2);

        // ── Efficiency / turnover (18,6) ───────────────────────────────
        builder.Property(e => e.DaysOfSalesOutstanding).HasPrecision(18, 6);
        builder.Property(e => e.DaysOfPayablesOutstanding).HasPrecision(18, 6);
        builder.Property(e => e.DaysOfInventoryOutstanding).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCycle).HasPrecision(18, 6);
        builder.Property(e => e.CashConversionCycle).HasPrecision(18, 6);

        // ── Cash flow (24,2) ───────────────────────────────────────────
        builder.Property(e => e.FreeCashFlowToEquity).HasPrecision(24, 2);
        builder.Property(e => e.FreeCashFlowToFirm).HasPrecision(24, 2);

        // ── Asset values (24,2) ────────────────────────────────────────
        builder.Property(e => e.TangibleAssetValue).HasPrecision(24, 2);
        builder.Property(e => e.NetCurrentAssetValue).HasPrecision(24, 2);
    }
}
