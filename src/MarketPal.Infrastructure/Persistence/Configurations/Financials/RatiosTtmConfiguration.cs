using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class RatiosTtmConfiguration : IEntityTypeConfiguration<RatiosTtm>
{
    public void Configure(EntityTypeBuilder<RatiosTtm> builder)
    {
        builder.ToTable("ratios_ttm", "financials");

        builder.HasKey(e => e.Id);

        // ── Unique constraint: one TTM record per stock ────────────────
        builder.HasIndex(e => e.StockId).IsUnique();

        // ── Relationship ───────────────────────────────────────────────
        builder.HasOne(e => e.Stock)
            .WithOne(s => s.RatiosTtm)
            .HasForeignKey<RatiosTtm>(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Profitability margins (18,6) ───────────────────────────────
        builder.Property(e => e.GrossProfitMargin).HasPrecision(18, 6);
        builder.Property(e => e.EbitMargin).HasPrecision(18, 6);
        builder.Property(e => e.EbitdaMargin).HasPrecision(18, 6);
        builder.Property(e => e.OperatingProfitMargin).HasPrecision(18, 6);
        builder.Property(e => e.PretaxProfitMargin).HasPrecision(18, 6);
        builder.Property(e => e.ContinuousOperationsProfitMargin).HasPrecision(18, 6);
        builder.Property(e => e.NetProfitMargin).HasPrecision(18, 6);
        builder.Property(e => e.BottomLineProfitMargin).HasPrecision(18, 6);

        // ── Efficiency / turnover (18,6) ───────────────────────────────
        builder.Property(e => e.ReceivablesTurnover).HasPrecision(18, 6);
        builder.Property(e => e.PayablesTurnover).HasPrecision(18, 6);
        builder.Property(e => e.InventoryTurnover).HasPrecision(18, 6);
        builder.Property(e => e.FixedAssetTurnover).HasPrecision(18, 6);
        builder.Property(e => e.AssetTurnover).HasPrecision(18, 6);

        // ── Liquidity (18,6) ───────────────────────────────────────────
        builder.Property(e => e.CurrentRatio).HasPrecision(18, 6);
        builder.Property(e => e.QuickRatio).HasPrecision(18, 6);
        builder.Property(e => e.SolvencyRatio).HasPrecision(18, 6);
        builder.Property(e => e.CashRatio).HasPrecision(18, 6);

        // ── Valuation (18,6) ───────────────────────────────────────────
        builder.Property(e => e.PriceToEarningsRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToEarningsGrowthRatio).HasPrecision(18, 6);
        builder.Property(e => e.ForwardPriceToEarningsGrowthRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToBookRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToSalesRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToFreeCashFlowRatio).HasPrecision(18, 6);
        builder.Property(e => e.PriceToOperatingCashFlowRatio).HasPrecision(18, 6);

        // ── Leverage (18,6) ────────────────────────────────────────────
        builder.Property(e => e.DebtToAssetsRatio).HasPrecision(18, 6);
        builder.Property(e => e.DebtToEquityRatio).HasPrecision(18, 6);
        builder.Property(e => e.DebtToCapitalRatio).HasPrecision(18, 6);
        builder.Property(e => e.LongTermDebtToCapitalRatio).HasPrecision(18, 6);
        builder.Property(e => e.FinancialLeverageRatio).HasPrecision(18, 6);

        // ── Cash flow (18,6) ───────────────────────────────────────────
        builder.Property(e => e.WorkingCapitalTurnoverRatio).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCashFlowRatio).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCashFlowSalesRatio).HasPrecision(18, 6);
        builder.Property(e => e.FreeCashFlowOperatingCashFlowRatio).HasPrecision(18, 6);
        builder.Property(e => e.DebtServiceCoverageRatio).HasPrecision(18, 6);
        builder.Property(e => e.InterestCoverageRatio).HasPrecision(18, 6);
        builder.Property(e => e.ShortTermOperatingCashFlowCoverageRatio).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCashFlowCoverageRatio).HasPrecision(18, 6);
        builder.Property(e => e.CapitalExpenditureCoverageRatio).HasPrecision(18, 6);

        // ── Dividend (18,6) ────────────────────────────────────────────
        builder.Property(e => e.DividendPaidAndCapexCoverageRatio).HasPrecision(18, 6);
        builder.Property(e => e.DividendPayoutRatio).HasPrecision(18, 6);
        builder.Property(e => e.DividendYield).HasPrecision(18, 6);
        builder.Property(e => e.DividendPerShare).HasPrecision(18, 6);

        // ── Per-share metrics (18,6) ───────────────────────────────────
        builder.Property(e => e.RevenuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.NetIncomePerShare).HasPrecision(18, 6);
        builder.Property(e => e.InterestDebtPerShare).HasPrecision(18, 6);
        builder.Property(e => e.CashPerShare).HasPrecision(18, 6);
        builder.Property(e => e.BookValuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.TangibleBookValuePerShare).HasPrecision(18, 6);
        builder.Property(e => e.ShareholdersEquityPerShare).HasPrecision(18, 6);
        builder.Property(e => e.OperatingCashFlowPerShare).HasPrecision(18, 6);
        builder.Property(e => e.CapexPerShare).HasPrecision(18, 6);
        builder.Property(e => e.FreeCashFlowPerShare).HasPrecision(18, 6);

        // ── Absolute value metric (24,2) — can reach hundreds of billions
        builder.Property(e => e.EnterpriseValue).HasPrecision(24, 2);

        // ── Other ratios (18,6) ────────────────────────────────────────
        builder.Property(e => e.NetIncomePerEbt).HasPrecision(18, 6);
        builder.Property(e => e.EbtPerEbit).HasPrecision(18, 6);
        builder.Property(e => e.PriceToFairValue).HasPrecision(18, 6);
        builder.Property(e => e.DebtToMarketCap).HasPrecision(18, 6);
        builder.Property(e => e.EffectiveTaxRate).HasPrecision(18, 6);
        builder.Property(e => e.EnterpriseValueMultiple).HasPrecision(18, 6);
    }
}
