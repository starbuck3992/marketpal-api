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

        // ── Per-share metrics (18,6) ───────────────────────────────────
        builder.Property(e => e.RevenuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.NetIncomePerShare).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCashFlowPerShare).HasPrecision(18, 6);
        builder.Property(e => e.FreeCashFlowPerShare).HasPrecision(18, 6);
        builder.Property(e => e.CashPerShare).HasPrecision(18, 6);
        builder.Property(e => e.BookValuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.TangibleBookValuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.ShareholdersEquityPerShare).HasPrecision(18, 6);
        builder.Property(e => e.InterestDebtPerShare).HasPrecision(18, 6);
        builder.Property(e => e.CapexPerShare).HasPrecision(18, 6);

        // ── Valuation ratios (18,6) ────────────────────────────────────
        builder.Property(e => e.PeRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToSalesRatio).HasPrecision(18, 6);
        builder.Property(e => e.PbRatio).HasPrecision(18, 6);
        builder.Property(e => e.PtbRatio).HasPrecision(18, 6);
        builder.Property(e => e.EvToSales).HasPrecision(18, 6);
        builder.Property(e => e.EnterpriseValueOverEbitda).HasPrecision(18, 6);
        builder.Property(e => e.EvToOperatingCashFlow).HasPrecision(18, 6);
        builder.Property(e => e.EvToFreeCashFlow).HasPrecision(18, 6);
        builder.Property(e => e.PocfRatio).HasPrecision(18, 6);
        builder.Property(e => e.PfcfRatio).HasPrecision(18, 6);

        // ── Yield & payout (18,6) ──────────────────────────────────────
        builder.Property(e => e.EarningsYield).HasPrecision(18, 6);
        builder.Property(e => e.FreeCashFlowYield).HasPrecision(18, 6);
        builder.Property(e => e.DividendYield).HasPrecision(18, 6);
        builder.Property(e => e.PayoutRatio).HasPrecision(18, 6);

        // ── Profitability & quality (18,6) ─────────────────────────────
        builder.Property(e => e.Roic).HasPrecision(18, 6);
        builder.Property(e => e.ReturnOnTangibleAssets).HasPrecision(18, 6);
        builder.Property(e => e.Roe).HasPrecision(18, 6);
        builder.Property(e => e.IncomeQuality).HasPrecision(18, 6);

        // ── Leverage & liquidity (18,6) ────────────────────────────────
        builder.Property(e => e.DebtToEquity).HasPrecision(18, 6);
        builder.Property(e => e.DebtToAssets).HasPrecision(18, 6);
        builder.Property(e => e.NetDebtToEbitda).HasPrecision(18, 6);
        builder.Property(e => e.CurrentRatio).HasPrecision(18, 6);
        builder.Property(e => e.InterestCoverage).HasPrecision(18, 6);

        // ── Efficiency / turnover (18,6) ───────────────────────────────
        builder.Property(e => e.DaysSalesOutstanding).HasPrecision(18, 6);
        builder.Property(e => e.DaysPayablesOutstanding).HasPrecision(18, 6);
        builder.Property(e => e.DaysOfInventoryOnHand).HasPrecision(18, 6);
        builder.Property(e => e.ReceivablesTurnover).HasPrecision(18, 6);
        builder.Property(e => e.PayablesTurnover).HasPrecision(18, 6);
        builder.Property(e => e.InventoryTurnover).HasPrecision(18, 6);

        // ── Absolute value metrics (24,2) ──────────────────────────────
        builder.Property(e => e.MarketCap).HasPrecision(24, 2);
        builder.Property(e => e.EnterpriseValue).HasPrecision(24, 2);
        builder.Property(e => e.WorkingCapital).HasPrecision(24, 2);
        builder.Property(e => e.TangibleAssetValue).HasPrecision(24, 2);
        builder.Property(e => e.NetCurrentAssetValue).HasPrecision(24, 2);

        // ── Graham metrics (18,4) ──────────────────────────────────────
        builder.Property(e => e.GrahamNumber).HasPrecision(18, 4);
        builder.Property(e => e.GrahamNetNet).HasPrecision(18, 4);
    }
}
