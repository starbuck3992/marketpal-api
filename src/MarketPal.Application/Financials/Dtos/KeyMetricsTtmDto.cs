using MarketPal.Domain.Financials;

namespace MarketPal.Application.Financials.Dtos;

public record KeyMetricsTtmDto(
    // Enterprise value & multiples
    decimal? MarketCap,
    decimal? EnterpriseValue,
    decimal? EvToSales,
    decimal? EvToOperatingCashFlow,
    decimal? EvToFreeCashFlow,
    decimal? EvToEbitda,
    decimal? NetDebtToEbitda,

    // Liquidity
    decimal? CurrentRatio,

    // Quality
    decimal? IncomeQuality,

    // Graham
    decimal? GrahamNumber,
    decimal? GrahamNetNet,

    // Tax & interest burden
    decimal? TaxBurden,
    decimal? InterestBurden,

    // Capital
    decimal? WorkingCapital,
    decimal? InvestedCapital,

    // Returns
    decimal? ReturnOnAssets,
    decimal? OperatingReturnOnAssets,
    decimal? ReturnOnTangibleAssets,
    decimal? ReturnOnEquity,
    decimal? ReturnOnInvestedCapital,
    decimal? ReturnOnCapitalEmployed,

    // Yields
    decimal? EarningsYield,
    decimal? FreeCashFlowYield,

    // Capex ratios
    decimal? CapexToOperatingCashFlow,
    decimal? CapexToDepreciation,
    decimal? CapexToRevenue,

    // Revenue ratios
    decimal? SgaToRevenue,
    decimal? RndToRevenue,
    decimal? StockBasedCompensationToRevenue,
    decimal? IntangiblesToTotalAssets,

    // Averages
    decimal? AverageReceivables,
    decimal? AveragePayables,
    decimal? AverageInventory,

    // Efficiency / turnover
    decimal? DaysOfSalesOutstanding,
    decimal? DaysOfPayablesOutstanding,
    decimal? DaysOfInventoryOutstanding,
    decimal? OperatingCycle,
    decimal? CashConversionCycle,

    // Cash flow
    decimal? FreeCashFlowToEquity,
    decimal? FreeCashFlowToFirm,

    // Asset values
    decimal? TangibleAssetValue,
    decimal? NetCurrentAssetValue
)
{
    /// <summary>
    /// Maps a <see cref="KeyMetricsTtm"/> entity to the DTO. Shared by the single-ticker
    /// and batch handlers so the field list lives in one place.
    /// </summary>
    public static KeyMetricsTtmDto FromEntity(KeyMetricsTtm m) => new(
        MarketCap: m.MarketCap,
        EnterpriseValue: m.EnterpriseValue,
        EvToSales: m.EvToSales,
        EvToOperatingCashFlow: m.EvToOperatingCashFlow,
        EvToFreeCashFlow: m.EvToFreeCashFlow,
        EvToEbitda: m.EvToEbitda,
        NetDebtToEbitda: m.NetDebtToEbitda,
        CurrentRatio: m.CurrentRatio,
        IncomeQuality: m.IncomeQuality,
        GrahamNumber: m.GrahamNumber,
        GrahamNetNet: m.GrahamNetNet,
        TaxBurden: m.TaxBurden,
        InterestBurden: m.InterestBurden,
        WorkingCapital: m.WorkingCapital,
        InvestedCapital: m.InvestedCapital,
        ReturnOnAssets: m.ReturnOnAssets,
        OperatingReturnOnAssets: m.OperatingReturnOnAssets,
        ReturnOnTangibleAssets: m.ReturnOnTangibleAssets,
        ReturnOnEquity: m.ReturnOnEquity,
        ReturnOnInvestedCapital: m.ReturnOnInvestedCapital,
        ReturnOnCapitalEmployed: m.ReturnOnCapitalEmployed,
        EarningsYield: m.EarningsYield,
        FreeCashFlowYield: m.FreeCashFlowYield,
        CapexToOperatingCashFlow: m.CapexToOperatingCashFlow,
        CapexToDepreciation: m.CapexToDepreciation,
        CapexToRevenue: m.CapexToRevenue,
        SgaToRevenue: m.SgaToRevenue,
        RndToRevenue: m.RndToRevenue,
        StockBasedCompensationToRevenue: m.StockBasedCompensationToRevenue,
        IntangiblesToTotalAssets: m.IntangiblesToTotalAssets,
        AverageReceivables: m.AverageReceivables,
        AveragePayables: m.AveragePayables,
        AverageInventory: m.AverageInventory,
        DaysOfSalesOutstanding: m.DaysOfSalesOutstanding,
        DaysOfPayablesOutstanding: m.DaysOfPayablesOutstanding,
        DaysOfInventoryOutstanding: m.DaysOfInventoryOutstanding,
        OperatingCycle: m.OperatingCycle,
        CashConversionCycle: m.CashConversionCycle,
        FreeCashFlowToEquity: m.FreeCashFlowToEquity,
        FreeCashFlowToFirm: m.FreeCashFlowToFirm,
        TangibleAssetValue: m.TangibleAssetValue,
        NetCurrentAssetValue: m.NetCurrentAssetValue
    );
}
