using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestructureKeyMetricsTtmToMatchFmpResponse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BookValuePerShare",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "CapexPerShare",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "CashPerShare",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DaysOfInventoryOnHand",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DaysPayablesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DaysSalesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DebtToAssets",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DebtToEquity",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "DividendYield",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "EnterpriseValueOverEbitda",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.RenameColumn(
                name: "TangibleBookValuePerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "TaxBurden");

            migrationBuilder.RenameColumn(
                name: "ShareholdersEquityPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "StockBasedCompensationToRevenue");

            migrationBuilder.RenameColumn(
                name: "Roic",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "SgaToRevenue");

            migrationBuilder.RenameColumn(
                name: "Roe",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "RndToRevenue");

            migrationBuilder.RenameColumn(
                name: "RevenuePerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ReturnOnInvestedCapital");

            migrationBuilder.RenameColumn(
                name: "ReceivablesTurnover",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ReturnOnEquity");

            migrationBuilder.RenameColumn(
                name: "PtbRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ReturnOnCapitalEmployed");

            migrationBuilder.RenameColumn(
                name: "PriceToSalesRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ReturnOnAssets");

            migrationBuilder.RenameColumn(
                name: "PocfRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "OperatingReturnOnAssets");

            migrationBuilder.RenameColumn(
                name: "PfcfRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "OperatingCycle");

            migrationBuilder.RenameColumn(
                name: "PeRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "InterestBurden");

            migrationBuilder.RenameColumn(
                name: "PbRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "IntangiblesToTotalAssets");

            migrationBuilder.RenameColumn(
                name: "PayoutRatio",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "EvToEbitda");

            migrationBuilder.RenameColumn(
                name: "PayablesTurnover",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "DaysOfSalesOutstanding");

            migrationBuilder.RenameColumn(
                name: "OperatingCashFlowPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "DaysOfPayablesOutstanding");

            migrationBuilder.RenameColumn(
                name: "NetIncomePerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "DaysOfInventoryOutstanding");

            migrationBuilder.RenameColumn(
                name: "InventoryTurnover",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "CashConversionCycle");

            migrationBuilder.RenameColumn(
                name: "InterestDebtPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "CapexToRevenue");

            migrationBuilder.RenameColumn(
                name: "InterestCoverage",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "CapexToOperatingCashFlow");

            migrationBuilder.RenameColumn(
                name: "FreeCashFlowPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "CapexToDepreciation");

            migrationBuilder.AddColumn<decimal>(
                name: "AverageInventory",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AveragePayables",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AverageReceivables",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FreeCashFlowToEquity",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FreeCashFlowToFirm",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InvestedCapital",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(24,2)",
                precision: 24,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AverageInventory",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "AveragePayables",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "AverageReceivables",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "FreeCashFlowToEquity",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "FreeCashFlowToFirm",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.DropColumn(
                name: "InvestedCapital",
                schema: "financials",
                table: "key_metrics_ttm");

            migrationBuilder.RenameColumn(
                name: "TaxBurden",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "TangibleBookValuePerShare");

            migrationBuilder.RenameColumn(
                name: "StockBasedCompensationToRevenue",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ShareholdersEquityPerShare");

            migrationBuilder.RenameColumn(
                name: "SgaToRevenue",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "Roic");

            migrationBuilder.RenameColumn(
                name: "RndToRevenue",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "Roe");

            migrationBuilder.RenameColumn(
                name: "ReturnOnInvestedCapital",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "RevenuePerShare");

            migrationBuilder.RenameColumn(
                name: "ReturnOnEquity",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "ReceivablesTurnover");

            migrationBuilder.RenameColumn(
                name: "ReturnOnCapitalEmployed",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PtbRatio");

            migrationBuilder.RenameColumn(
                name: "ReturnOnAssets",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PriceToSalesRatio");

            migrationBuilder.RenameColumn(
                name: "OperatingReturnOnAssets",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PocfRatio");

            migrationBuilder.RenameColumn(
                name: "OperatingCycle",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PfcfRatio");

            migrationBuilder.RenameColumn(
                name: "InterestBurden",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PeRatio");

            migrationBuilder.RenameColumn(
                name: "IntangiblesToTotalAssets",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PbRatio");

            migrationBuilder.RenameColumn(
                name: "EvToEbitda",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PayoutRatio");

            migrationBuilder.RenameColumn(
                name: "DaysOfSalesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "PayablesTurnover");

            migrationBuilder.RenameColumn(
                name: "DaysOfPayablesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "OperatingCashFlowPerShare");

            migrationBuilder.RenameColumn(
                name: "DaysOfInventoryOutstanding",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "NetIncomePerShare");

            migrationBuilder.RenameColumn(
                name: "CashConversionCycle",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "InventoryTurnover");

            migrationBuilder.RenameColumn(
                name: "CapexToRevenue",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "InterestDebtPerShare");

            migrationBuilder.RenameColumn(
                name: "CapexToOperatingCashFlow",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "InterestCoverage");

            migrationBuilder.RenameColumn(
                name: "CapexToDepreciation",
                schema: "financials",
                table: "key_metrics_ttm",
                newName: "FreeCashFlowPerShare");

            migrationBuilder.AddColumn<decimal>(
                name: "BookValuePerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CapexPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CashPerShare",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DaysOfInventoryOnHand",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DaysPayablesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DaysSalesOutstanding",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DebtToAssets",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DebtToEquity",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DividendYield",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EnterpriseValueOverEbitda",
                schema: "financials",
                table: "key_metrics_ttm",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);
        }
    }
}
