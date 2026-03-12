using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MarketPal.Application.Financials.Queries.GetKeyMetricsTtm;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("stocks/{ticker}")]
public class FinancialsController(ISender sender) : ControllerBase
{
    public const int DefaultLimit = 5;
    
    [HttpGet("income-statements")]
    public async Task<IActionResult> GetIncomeStatements(
        string ticker, [FromQuery] int? limit, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(new GetIncomeStatementsQuery(ticker, limit ?? DefaultLimit, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("balance-sheets")]
    public async Task<IActionResult> GetBalanceSheets(
        string ticker, [FromQuery] int? limit, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(new GetBalanceSheetsQuery(ticker, limit ?? DefaultLimit, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("cash-flow-statements")]
    public async Task<IActionResult> GetCashFlowStatements(
        string ticker, [FromQuery] int? limit, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(new GetCashFlowStatementsQuery(ticker, limit ?? DefaultLimit, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }
    
    [HttpGet("key-metrics-ttm")]
    public async Task<IActionResult> GetKeyMetricsTtm(string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetKeyMetricsTtmQuery(ticker), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }
}
