using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;

namespace MarketPal.Application.Common.Interfaces;

public interface IFmpClient
{
    Task<List<FmpCompanyProfileData>> GetBulkCompanyProfilesAsync(int part, CancellationToken ct = default);

    Task<List<FmpStockQuoteData>> GetBulkStockQuotesAsync(int part, CancellationToken ct = default);
    
    Task<List<FmpIncomeStatementData>> GetBulkIncomeStatementsAsync(int year, string period, CancellationToken ct = default);

    Task<List<FmpBalanceSheetData>> GetBulkBalanceSheetsAsync(int year, string period, CancellationToken ct = default);

    Task<List<FmpCashFlowStatementData>> GetBulkCashFlowStatementsAsync(int year, string period, CancellationToken ct = default);
    
    Task<List<FmpKeyMetricsTtmData>> GetBulkKeyMetricsTtmAsync(CancellationToken ct = default);

    Task<List<FmpRatiosTtmData>> GetBulkRatiosTtmAsync(CancellationToken ct = default);

    Task<List<FmpRevenueProductSegmentationData>> GetRevenueProductSegmentationAsync(
        string symbol, string period = "annual", CancellationToken ct = default);

    Task<List<FmpRevenueGeographicSegmentationData>> GetRevenueGeographicSegmentationAsync(
        string symbol, string period = "annual", CancellationToken ct = default);

    Task<List<FmpStockNewsData>> GetStockNewsAsync(
        int page = 0, int limit = 100, CancellationToken ct = default);

    Task<List<FmpStockNewsData>> GetStockNewsByTickerAsync(
        string ticker, int page = 0, int limit = 100, string? from = null, string? to = null, CancellationToken ct = default);

    Task<List<FmpPressReleaseData>> GetPressReleasesAsync(
        int page = 0, int limit = 100, CancellationToken ct = default);

    Task<List<FmpPressReleaseData>> GetPressReleasesByTickerAsync(
        string ticker, int page = 0, int limit = 100, string? from = null, string? to = null, CancellationToken ct = default);

    Task<List<FmpInsiderTradeData>> GetInsiderTradingLatestAsync(
        int page = 0, int limit = 100, CancellationToken ct = default);

    Task<List<FmpInsiderTradeData>> GetInsiderTradingSearchAsync(
        string symbol, int page = 0, int limit = 100, CancellationToken ct = default);

    Task<List<FmpKeyMetricsData>> GetKeyMetricsAsync(
        string symbol, int limit = 40, string period = "annual", CancellationToken ct = default);

    Task<List<FmpRatiosData>> GetRatiosAsync(
        string symbol, int limit = 40, string period = "annual", CancellationToken ct = default);

    Task<List<FmpAnalystEstimateData>> GetAnalystEstimatesAsync(
        string symbol, string period = "annual", int limit = 10, CancellationToken ct = default);

    Task<List<FmpEarningsCalendarData>> GetEarningsCalendarAsync(
        DateOnly from, DateOnly to, int page = 0, CancellationToken ct = default);

    Task<List<FmpHistoricalPriceData>> GetHistoricalPriceEodAsync(
        string symbol, string from, string to, CancellationToken ct = default);

    Task<FmpGradesConsensusData?> GetGradesConsensusAsync(
        string symbol, CancellationToken ct = default);

    Task<FmpPriceTargetConsensusData?> GetPriceTargetConsensusAsync(
        string symbol, CancellationToken ct = default);

    Task<List<FmpInstitutional13FDateData>> GetInstitutional13FDatesAsync(
        string cik, CancellationToken ct = default);

    Task<FmpInstitutional13FPerformanceData?> GetInstitutional13FPerformanceAsync(
        string cik, CancellationToken ct = default);

    Task<List<FmpInstitutional13FSectorData>> GetInstitutional13FSectorsAsync(
        string cik, int year, int quarter, CancellationToken ct = default);

    Task<List<FmpInstitutionalOwnershipListItemData>> GetInstitutionalOwnershipListAsync(
        CancellationToken ct = default);

    Task<List<FmpInstitutional13FPortfolioHoldingData>> GetInstitutional13FPortfolioHoldingsAsync(
        string cik, DateOnly date, CancellationToken ct = default);

    Task<List<FmpInstitutional13FLatestFilingData>> GetInstitutional13FLatestFilingsAsync(
        int page, int limit = 100, CancellationToken ct = default);

    Task<List<FmpStockInstitutionalHolderData>> GetStockInstitutionalHoldersAsync(
        string symbol, int year, int quarter, int page, int limit = 100, CancellationToken ct = default);

    Task<FmpStockPositionsSummaryData?> GetStockPositionsSummaryAsync(
        string symbol, int year, int quarter, CancellationToken ct = default);

    Task<List<FmpSymbolChangeItemData>> GetSymbolChangeListAsync(
        int limit, CancellationToken ct = default);
}