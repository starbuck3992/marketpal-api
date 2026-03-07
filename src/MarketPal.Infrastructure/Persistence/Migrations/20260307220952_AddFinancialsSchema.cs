using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "financials");

            migrationBuilder.CreateTable(
                name: "balance_sheets",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Period = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    ReportedCurrency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    FilingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AcceptedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Cik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CashAndCashEquivalents = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    ShortTermInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CashAndShortTermInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetReceivables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccountsReceivables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherReceivables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Inventory = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Prepaids = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherCurrentAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalCurrentAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    PropertyPlantEquipmentNet = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Goodwill = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    IntangibleAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    GoodwillAndIntangibleAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    LongTermInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TaxAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherNonCurrentAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalNonCurrentAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalAssets = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalPayables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccountPayables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherPayables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccruedExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    ShortTermDebt = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CapitalLeaseObligationsCurrent = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TaxPayables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DeferredRevenue = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherCurrentLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalCurrentLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    LongTermDebt = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CapitalLeaseObligationsNonCurrent = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DeferredRevenueNonCurrent = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DeferredTaxLiabilitiesNonCurrent = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherNonCurrentLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalNonCurrentLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CapitalLeaseObligations = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalLiabilities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TreasuryStock = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    PreferredStock = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CommonStock = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    RetainedEarnings = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AdditionalPaidInCapital = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccumulatedOtherComprehensiveIncomeLoss = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherTotalStockholdersEquity = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalStockholdersEquity = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalEquity = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    MinorityInterest = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalLiabilitiesAndTotalEquity = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalDebt = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetDebt = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_balance_sheets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_balance_sheets_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cash_flow_statements",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Period = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    ReportedCurrency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    FilingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AcceptedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Cik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NetIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DepreciationAndAmortization = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DeferredIncomeTax = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    StockBasedCompensation = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    ChangeInWorkingCapital = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccountsReceivables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Inventory = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AccountsPayables = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherWorkingCapital = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherNonCashItems = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetCashProvidedByOperatingActivities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    InvestmentsInPropertyPlantAndEquipment = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    AcquisitionsNet = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    PurchasesOfInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SalesMaturitiesOfInvestments = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherInvestingActivities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetCashProvidedByInvestingActivities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetDebtIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    LongTermNetDebtIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    ShortTermNetDebtIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetStockIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetCommonStockIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CommonStockIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CommonStockRepurchased = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetPreferredStockIssuance = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetDividendsPaid = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CommonDividendsPaid = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    PreferredDividendsPaid = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherFinancingActivities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetCashProvidedByFinancingActivities = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EffectOfForexChangesOnCash = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetChangeInCash = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CashAtEndOfPeriod = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CashAtBeginningOfPeriod = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OperatingCashFlow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CapitalExpenditure = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    FreeCashFlow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    IncomeTaxesPaid = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    InterestPaid = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_flow_statements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cash_flow_statements_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "income_statements",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Period = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    ReportedCurrency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    FilingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AcceptedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Cik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Revenue = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CostOfRevenue = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    GrossProfit = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    ResearchAndDevelopmentExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    GeneralAndAdministrativeExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SellingAndMarketingExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SellingGeneralAndAdministrativeExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OperatingExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    CostAndExpenses = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetInterestIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    InterestIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    InterestExpense = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    DepreciationAndAmortization = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Ebitda = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Ebit = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NonOperatingIncomeExcludingInterest = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OperatingIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    TotalOtherIncomeExpensesNet = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    IncomeBeforeTax = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    IncomeTaxExpense = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeFromContinuingOperations = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeFromDiscontinuedOperations = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    OtherAdjustmentsToNetIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeDeductions = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    BottomLineNetIncome = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    Eps = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    EpsDiluted = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    WeightedAverageShsOut = table.Column<decimal>(type: "numeric(24,0)", precision: 24, scale: 0, nullable: false),
                    WeightedAverageShsOutDil = table.Column<decimal>(type: "numeric(24,0)", precision: 24, scale: 0, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_income_statements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_income_statements_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_balance_sheets_StockId_Date_Period",
                schema: "financials",
                table: "balance_sheets",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cash_flow_statements_StockId_Date_Period",
                schema: "financials",
                table: "cash_flow_statements",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_income_statements_StockId_Date_Period",
                schema: "financials",
                table: "income_statements",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "balance_sheets",
                schema: "financials");

            migrationBuilder.DropTable(
                name: "cash_flow_statements",
                schema: "financials");

            migrationBuilder.DropTable(
                name: "income_statements",
                schema: "financials");
        }
    }
}
