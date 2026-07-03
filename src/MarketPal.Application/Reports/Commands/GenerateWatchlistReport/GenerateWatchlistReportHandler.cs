using System.Text.Json;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Helpers;
using MarketPal.Application.Reports.Dtos;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Reports;
using MarketPal.Domain.Watchlist;
using MediatR;

namespace MarketPal.Application.Reports.Commands.GenerateWatchlistReport;

public class GenerateWatchlistReportHandler(
    IUserRepository userRepository,
    IWatchlistRepository watchlistRepository,
    IStockRepository stockRepository,
    IStockNewsRepository stockNewsRepository,
    IPressReleaseRepository pressReleaseRepository,
    IInsiderTradeRepository insiderTradeRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    IFmpClient fmpClient,
    IReportRepository reportRepository,
    IAnthropicClient anthropicClient)
    : IRequestHandler<GenerateWatchlistReportCommand, GenerateWatchlistReportResult>
{
    // Top-N selection — keeps Claude's input payload bounded regardless of watchlist size.
    private const int MaxCandidates = 10;

    // Per-signal weights for scoring. Earnings ≫ insider ≫ news/PR. Price change adds linearly.
    private const decimal EarningsWeight = 10m;
    private const decimal InsiderTradeWeight = 3m;
    private const decimal NewsWeight = 1m;
    private const decimal PressReleaseWeight = 1m;

    // Per-signal caps — prevent one noisy stock (e.g., 30 news articles) from monopolising
    // the top-N at the expense of stocks with more substantive but less voluminous events.
    private const int NewsCap = 5;
    private const int PressReleaseCap = 5;
    private const int InsiderTradeCap = 5;
    private const int EarningsCap = 2;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GenerateWatchlistReportResult> Handle(
        GenerateWatchlistReportCommand request, CancellationToken ct)
    {
        // ── Cheap checks first — these bail without charging tokens ───────────

        // 1. Watchlist ownership check
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new GenerateWatchlistReportResult(GenerateWatchlistReportOutcome.WatchlistNotFound, null, null);

        // 2. Compute previous completed week (Mon-Sun)
        var (weekStart, weekEnd) = PreviousCompletedWeek(DateOnly.FromDateTime(DateTime.UtcNow));

        // 3. Idempotency — if report already exists for this user/watchlist/week, return it.
        //    Free: the user already paid for this exact result on the original generation.
        var existing = await reportRepository.FindAsync(
            request.UserId, request.WatchlistId, ReportTypes.WatchlistWeekly, weekStart, ct);
        if (existing is not null)
        {
            var existingDto = JsonSerializer.Deserialize<WatchlistWeeklyReportDto>(existing.Content, JsonOptions);
            return new GenerateWatchlistReportResult(GenerateWatchlistReportOutcome.AlreadyExists, existing.Id, existingDto);
        }

        // 4. Get watchlist stocks + the user's per-stock metadata (targets, note, reason).
        var watchlistStocks = await watchlistRepository.GetStocksWithDetailsAsync(request.WatchlistId, ct);
        if (watchlistStocks.Count == 0)
            return new GenerateWatchlistReportResult(GenerateWatchlistReportOutcome.EmptyWatchlist, null, null);

        var tickers = watchlistStocks.Select(ws => ws.Stock.Ticker).ToList();
        var metadataByStockId = watchlistStocks.ToDictionary(ws => ws.StockId);

        // The report is generated once per (user, watchlist, week) and belongs to a single user, so it's
        // written directly in that user's language — the English-canonical + lazy-translate model only pays
        // off for the shared AI summaries (one row served to many users). Here there's one owner.
        var language = await userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;

        // ── Token gate — atomic conditional UPDATE prevents double-spend ──────

        const int cost = TokenCosts.GenerateWatchlistWeekly;

        var debited = await userRepository.TryDebitTokensAsync(request.UserId, cost, ct);
        if (!debited)
        {
            var user = await userRepository.GetByIdAsync(request.UserId, ct);
            return new GenerateWatchlistReportResult(
                GenerateWatchlistReportOutcome.InsufficientTokens,
                ReportId: null,
                Report: null,
                CurrentBalance: user?.TokenBalance ?? 0,
                RequiredAmount: cost);
        }

        // ── Expensive work — refund tokens if anything fails ──────────────────

        try
        {
            // 5. Gather data for all stocks
            var stockData = await GatherStockData(tickers, weekStart, weekEnd, ct);

            // 6. Score every stock and take the top N with non-zero score. A score of 0 means
            //    no events AND no price movement — passing it to Claude would just waste tokens
            //    on "nothing happened" filler. Sorting tie-breaks on |priceChangePct| desc then
            //    ticker asc for deterministic output across runs.
            var candidates = stockData
                .Select(d => (Data: d, Score: ComputeScore(d)))
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => Math.Abs(x.Data.PriceChangePct))
                .ThenBy(x => x.Data.Ticker)
                .Take(MaxCandidates)
                .Select(x => x.Data)
                .ToList();

            // 7. If no stock had any signal at all this week, persist a stub.
            //    Charged: Q1=A — Generated outcome always costs tokens, even on the stub path.
            if (candidates.Count == 0)
            {
                var stub = new WatchlistWeeklyReportDto(
                    weekStart, weekEnd,
                    language == UserLanguages.Czech
                        ? "Pro akcie v tomto watchlistu nebyla tento týden k dispozici žádná cenová data ani události."
                        : "No price or event data was available for this watchlist's stocks this week.",
                    [], tickers);
                var saved = await PersistReport(request, weekStart, weekEnd, stub, ct);
                return new GenerateWatchlistReportResult(GenerateWatchlistReportOutcome.Generated, saved.Id, stub);
            }

            // 8. Call Claude for analysis
            var quietTickers = stockData
                .Where(d => !candidates.Contains(d))
                .Select(d => d.Ticker)
                .ToList();

            var claudeOutput = await CallClaude(weekStart, weekEnd, candidates, quietTickers, metadataByStockId, language, ct);

            // 9. Compose final DTO (server-set fields + Claude's output)
            var finalReport = new WatchlistWeeklyReportDto(
                WeekStart: weekStart,
                WeekEnd: weekEnd,
                Summary: claudeOutput.Summary,
                Stocks: claudeOutput.Stocks,
                QuietStocks: quietTickers);

            // 10. Persist
            var report = await PersistReport(request, weekStart, weekEnd, finalReport, ct);

            return new GenerateWatchlistReportResult(GenerateWatchlistReportOutcome.Generated, report.Id, finalReport);
        }
        catch
        {
            // Refund on any failure after the debit. Use CancellationToken.None so the refund
            // still goes through even if the caller's token was cancelled (e.g., user closed
            // the browser mid-Claude-call).
            await userRepository.AddTokensAsync(request.UserId, cost, CancellationToken.None);
            throw;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    /// <summary>
    /// Returns Monday–Sunday of the most recently completed week relative to <paramref name="today"/>.
    /// E.g., today=Tue 2026-04-21 → week of 2026-04-13 (Mon) to 2026-04-19 (Sun).
    /// today=Mon 2026-04-20 → week of 2026-04-13 (Mon) to 2026-04-19 (Sun) — current week not yet complete.
    /// </summary>
    private static (DateOnly Start, DateOnly End) PreviousCompletedWeek(DateOnly today)
    {
        // DayOfWeek: Sunday=0, Monday=1, ..., Saturday=6.
        // Compute days since the most recent past Sunday (which is the last day of a completed week).
        var daysSincePastSunday = ((int)today.DayOfWeek + 7) % 7;
        if (daysSincePastSunday == 0) daysSincePastSunday = 7; // today is Sunday → use last week
        var sunday = today.AddDays(-daysSincePastSunday);
        var monday = sunday.AddDays(-6);
        return (monday, sunday);
    }

    private async Task<Dictionary<Guid, List<EarningsCalendarSnapshot>>> GetEarningsByStockId(
        List<string> tickers, DateOnly weekStart, DateOnly weekEnd, CancellationToken ct)
    {
        // Pull earnings ±7d around the report window so "upcoming this week" still surfaces watchpoints
        var from = weekStart.AddDays(-7);
        var to = weekEnd.AddDays(7);
        var earnings = await earningsCalendarRepository.GetByDateRangeAsync(from, to, tickers, ct);

        return earnings
            .GroupBy(e => e.StockId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => new EarningsCalendarSnapshot(
                        e.Date, e.EpsActual, e.EpsEstimated, e.RevenueActual, e.RevenueEstimated))
                    .ToList());
    }

    private async Task<List<StockData>> GatherStockData(List<string> tickers, DateOnly weekStart, DateOnly weekEnd, CancellationToken ct)
    {
        // 5. Resolve ticker → stockId
        var tickerIdMap = await stockRepository.GetTickerIdMapAsync(tickers, ct);

        // 6. Fetch per-stock data in parallel
        var fromUtc = weekStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = weekEnd.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var earningsByStockId = await GetEarningsByStockId(tickers, weekStart, weekEnd, ct);
        
        List<StockData> stockData = [];
        
        foreach(var kv in tickerIdMap)
        {
            var stockId = kv.Value;
            var ticker = kv.Key;
            
            var news = await stockNewsRepository.GetByStockIdAsync(stockId, fromUtc, toUtc, ct);
            var pressReleases = await pressReleaseRepository.GetByStockIdAsync(stockId, fromUtc, toUtc, ct);
            var insiderTrades = await insiderTradeRepository.GetByStockIdAsync(stockId, fromUtc, toUtc, ct);
            var prices = (await fmpClient.GetHistoricalPriceEodAsync(ticker, weekStart.ToString("yyyy-MM-dd"), weekEnd.ToString("yyyy-MM-dd"), ct)).OrderBy(p => p.Date).ToList();


            var newsSnapshots = news
                .Select(n => new NewsSnapshot(n.PublishedDate, n.Site, n.Title))
                .ToList();

            var pressReleaseSnapshots = pressReleases
                .Select(p => new NewsSnapshot(p.PublishedDate, p.Site, p.Title))
                .ToList();

            var insiderTradeSnapshots = insiderTrades
                .Select(t => new InsiderTradeSnapshot(
                    t.TransactionDate,
                    t.ReportingName,
                    InsiderTradeClassifier.GetCategory(t.TransactionType),
                    t.SecuritiesTransacted,
                    InsiderTradeClassifier.GetTransactionValue(t.SecuritiesTransacted, t.Price),
                    InsiderTradeClassifier.GetPercentageOfHoldings(
                        t.SecuritiesTransacted, t.SecuritiesOwned, t.AcquisitionOrDisposition)))
                .ToList();

            decimal priceChangePct = 0m;
            decimal? startPrice = null;
            decimal? endPrice = null;
            if (prices.Count >= 2)
            {
                startPrice = prices.First().Price;
                endPrice = prices.Last().Price;
                if (startPrice > 0)
                    priceChangePct = Math.Round((endPrice.Value - startPrice.Value) / startPrice.Value * 100m, 2);
            }

            earningsByStockId.TryGetValue(stockId, out var earnings);

            stockData.Add(new StockData(
                Ticker: ticker,
                StockId: stockId,
                PriceChangePct: priceChangePct,
                StartPrice: startPrice,
                EndPrice: endPrice,
                News: newsSnapshots,
                PressReleases: pressReleaseSnapshots,
                InsiderTrades: insiderTradeSnapshots,
                Earnings: earnings ?? []));
        }
        
        return stockData;
    }

    /// <summary>
    /// Composite relevance score for a single stock-week. Higher = more report-worthy.
    /// Tuned so 1 earnings ≈ 10% price move ≈ 10 news articles; insider trades sit in between.
    /// Per-signal counts are capped so a noisy week (30 news items) can't crowd out signal
    /// from quieter stocks that had a meaningful event.
    /// </summary>
    private static decimal ComputeScore(StockData d)
    {
        return Math.Min(d.Earnings.Count, EarningsCap) * EarningsWeight
             + Math.Min(d.InsiderTrades.Count, InsiderTradeCap) * InsiderTradeWeight
             + Math.Min(d.News.Count, NewsCap) * NewsWeight
             + Math.Min(d.PressReleases.Count, PressReleaseCap) * PressReleaseWeight
             + Math.Abs(d.PriceChangePct);
    }

    private async Task<ClaudeOutput> CallClaude(
        DateOnly weekStart,
        DateOnly weekEnd,
        List<StockData> candidates,
        List<string> quietTickers,
        Dictionary<Guid, WatchlistStock> metadataByStockId,
        string language,
        CancellationToken ct)
    {
        var languageName = language == UserLanguages.Czech ? "Czech" : "English";

        var systemPrompt =
            "You are a financial analyst writing concise weekly stock reports for retail investors. " +
            "You receive 7-day data per stock: price movement, news headlines, insider trades, and earnings events. " +
            "Your job:\n" +
            "1. Write a `summary` of up to 6 sentences synthesising the week across the watchlist — " +
            "biggest movers, common themes, key events. Be specific, cite numbers, no hype.\n" +
            "2. For each stock provided, output one entry with:\n" +
            "   - headline: 1-line synthesis of what happened.\n" +
            "   - drivers: bullet list of the specific events explaining the price movement.\n" +
            "   - outlook: \"Bullish\" | \"Bearish\" | \"Neutral\" based on the week's signals.\n" +
            "   - watchPoints: upcoming things to watch (earnings dates, executive moves).\n" +
            "   - positioningNote: ONLY when the stock includes a `userTargets` object (the user's own " +
            "watchlist entry). Write 1-2 sentences stating factually how the week's price sits relative to " +
            "their buyTarget/sellTarget and reason (Buy = watching for an entry, Sell = watching for an exit, " +
            "Hold = owns it, Watch = general interest) — e.g. the current price and its distance/percentage " +
            "from the target, or its movement toward/away from it this week; reflect their note if relevant. " +
            "This is PURE DATA AND OBSERVATION: NEVER give advice, NEVER say whether to buy/sell/hold, NEVER " +
            "call it a good/bad time or entry/exit. If the stock has no `userTargets`, OMIT positioningNote.\n" +
            $"Write all prose fields (summary, headline, drivers, watchPoints, positioningNote) in {languageName}. " +
            "Keep `outlook` as the exact English enum value (Bullish/Bearish/Neutral) — never translate it. " +
            "Tone: factual, no boilerplate, no disclaimers. Output via the submit_report tool.";

        var userPayload = new
        {
            weekStart = weekStart.ToString("yyyy-MM-dd"),
            weekEnd = weekEnd.ToString("yyyy-MM-dd"),
            quietStocks = quietTickers,
            stocks = candidates.Select(c => new
            {
                ticker = c.Ticker,
                priceChangePct = c.PriceChangePct,
                startPrice = c.StartPrice,
                endPrice = c.EndPrice,
                news = c.News,
                pressReleases = c.PressReleases,
                insiderTrades = c.InsiderTrades,
                earnings = c.Earnings,
                userTargets = BuildUserTargets(metadataByStockId.GetValueOrDefault(c.StockId))
            })
        };

        var userMessage = JsonSerializer.Serialize(userPayload, JsonOptions);

        var inputSchema = new
        {
            type = "object",
            properties = new
            {
                summary = new { type = "string" },
                stocks = new
                {
                    type = "array",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            ticker = new { type = "string" },
                            priceChangePct = new { type = "number" },
                            headline = new { type = "string" },
                            drivers = new { type = "array", items = new { type = "string" } },
                            outlook = new { type = "string", @enum = new[] { "Bullish", "Bearish", "Neutral" } },
                            watchPoints = new { type = "array", items = new { type = "string" } },
                            positioningNote = new { type = "string" }
                        },
                        required = new[] { "ticker", "priceChangePct", "headline", "drivers", "outlook", "watchPoints" }
                    }
                }
            },
            required = new[] { "summary", "stocks" }
        };

        var structuredOutput = await anthropicClient.GenerateStructuredAsync<ClaudeOutput>(
            systemPrompt: systemPrompt,
            userMessage: userMessage,
            toolName: "submit_report",
            toolDescription: "Submit the structured weekly watchlist report.",
            inputSchema: inputSchema,
            ct: ct);
        
        return structuredOutput;
    }

    /// <summary>The user's watchlist metadata for a stock as an anonymous object, or null when they set
    /// none — so it serializes as `userTargets: null` and Claude omits the positioning note.</summary>
    private static object? BuildUserTargets(WatchlistStock? ws)
    {
        if (ws is null ||
            (ws.BuyTarget is null && ws.SellTarget is null && ws.Reason is null && string.IsNullOrWhiteSpace(ws.Note)))
            return null;

        return new
        {
            buyTarget = ws.BuyTarget,
            sellTarget = ws.SellTarget,
            reason = ws.Reason?.ToString(),
            note = ws.Note
        };
    }

    private async Task<Report> PersistReport(
        GenerateWatchlistReportCommand request,
        DateOnly weekStart,
        DateOnly weekEnd,
        WatchlistWeeklyReportDto dto,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var report = new Report
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Type = ReportTypes.WatchlistWeekly,
            WatchlistId = request.WatchlistId,
            PeriodStart = weekStart,
            PeriodEnd = weekEnd,
            Content = JsonSerializer.Serialize(dto, JsonOptions),
            CreatedAt = now,
            UpdatedAt = now
        };
        reportRepository.Add(report);
        await reportRepository.SaveChangesAsync(ct);
        return report;
    }

    // ── Internal records used in the prompt and intermediate state ──────

    private record StockData(
        string Ticker,
        Guid StockId,
        decimal PriceChangePct,
        decimal? StartPrice,
        decimal? EndPrice,
        List<NewsSnapshot> News,
        List<NewsSnapshot> PressReleases,
        List<InsiderTradeSnapshot> InsiderTrades,
        List<EarningsCalendarSnapshot> Earnings);

    private record NewsSnapshot(DateTime PublishedDate, string Source, string Title);

    private record InsiderTradeSnapshot(
        DateTime TransactionDate,
        string ReportingName,
        string Category,
        decimal Quantity,
        decimal Value,
        decimal? PercentageOfHoldings);

    private record EarningsCalendarSnapshot(
        DateOnly Date,
        decimal? EpsActual,
        decimal? EpsEstimated,
        decimal? RevenueActual,
        decimal? RevenueEstimated);

    /// <summary>What we expect Claude to return via tool_use.</summary>
    private record ClaudeOutput(string Summary, List<StockReportItemDto> Stocks);
}
