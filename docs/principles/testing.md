# Testing

Rules for writing tests in MarketPal. Greenfield: the three test projects exist but hold only `UnitTest1.cs` placeholders — delete each placeholder in the first real PR for that project.

Applies to: coding agent + reviewer + humans

## Stack (already chosen — do NOT re-litigate)

The framework and mocking lib are fixed by what the `.csproj` files already reference. Match them; do not add a second framework or a second mocking lib.

| Concern | Choice | Evidence |
|---|---|---|
| Test framework | **xUnit** `2.9.3` | referenced in all three `*.csproj` |
| Assertions | **FluentAssertions** `8.8.0` | referenced in `MarketPal.Application.Tests.csproj` |
| Mocking | **Moq** `4.20.72` | referenced in `MarketPal.Application.Tests.csproj` |
| Coverage | coverlet.collector `6.0.4` | all three |
| Integration hosting | `Microsoft.AspNetCore.Mvc.Testing` + `Testcontainers.PostgreSql` | `MarketPal.Integration.Tests.csproj` only |

- Mocking lib is **Moq**, not NSubstitute — chosen because it is the one already wired into `MarketPal.Application.Tests.csproj`. NEVER introduce NSubstitute alongside it.
- `MarketPal.Domain.Tests.csproj` has **no** FluentAssertions/Moq. Pure Domain has no dependencies to mock; assert with plain xUnit there, OR add the two packages if a Domain test genuinely reads better with them (keep versions identical to the Application project).
- All three projects: `net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `<Using Include="Xunit" />` global.

## Project mapping — put the test in the right project

```
What you are testing                          →  Project
────────────────────────────────────────────────────────────────────────
Pure Domain entity/value logic                →  MarketPal.Domain.Tests
MediatR handler (deps mocked)                 →  MarketPal.Application.Tests
Pure Application helper/calculator/classifier →  MarketPal.Application.Tests
Localizer prose-merge (Anthropic client mocked)→ MarketPal.Application.Tests
EF repository, DbContext, real SQL, endpoint  →  MarketPal.Integration.Tests (deferred)
```

## WHAT to unit-test (do this now)

MUST have unit tests:

1. **MediatR handlers** — mock every injected interface (`I*Repository`, `IFmpClient`, `IAnthropicClient`, `ISummaryLocalizer`, `IUserRepository`, …). Handlers are thin orchestrators (see [../../src/MarketPal.Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md)); test the branch/flag decisions, not the mocked internals.
2. **Pure helpers/calculators/classifiers** in `Application/Common/` and `Application/Financials/Helpers/` — these are `static` + pure and have the richest edge cases. Cover at minimum:
   - `EarningsSurpriseCalculator.SurprisePct` ([../../src/MarketPal.Application/Common/EarningsSurpriseCalculator.cs](../../src/MarketPal.Application/Common/EarningsSurpriseCalculator.cs)) — beat/miss, null actual, null estimate, **estimate == 0 → null** (no divide-by-zero), rounding to 2dp.
   - `InsiderTradeClassifier` ([../../src/MarketPal.Application/Financials/Helpers/InsiderTradeClassifier.cs](../../src/MarketPal.Application/Financials/Helpers/InsiderTradeClassifier.cs)) — every `GetCategory`/`GetSentiment` code branch (`P`/`S`/`M`/`A`/`G`/other), empty string → `Other`/`Neutral`, `GetPercentageOfHoldings` disposition-vs-acquisition math, zero/negative denominator → null, `GetFormTypeBase` `"4/A"` → `"4"`.
   - `YoyGrowthCalculator.WithGrowth` ([../../src/MarketPal.Application/Common/YoyGrowthCalculator.cs](../../src/MarketPal.Application/Common/YoyGrowthCalculator.cs)) — empty list → `[]`, prior-year present → growth set, prior-year missing → growth stays null, **prior value 0 → growth null** (never Infinity), window trim (`fiscalYearFrom` excludes older rows but they still feed pairing).
   - `PropertyFilter` — requested field kept, non-requested `decimal?` nulled, metadata preserved, matching `{X}YoyGrowth` auto-kept, case-insensitive via `Normalize()`.
   - `FinancialStatementHasher.Compute` — same values on DTO vs entity → same hash; `1.50m` vs `1.5m` → same hash; declaration-order independence; null field handled.
3. **`SummaryLocalizer`** prose-merge ([../../src/MarketPal.Application/Ai/SummaryLocalizer.cs](../../src/MarketPal.Application/Ai/SummaryLocalizer.cs)) — mock `IAnthropicClient` + `IAiSummaryRepository`. Cover: English caller → `Content` returned, translator never called; Czech caller with `ContentCs` already set → cache-hit, translator never called; Czech caller, empty `ContentCs` → translate once + `SetContentCsAsync` persisted; **translation throws → fail-open to English `Content`**; code fields (`outlook`/`sentiment`) passed through verbatim, never sent to the model.

See [shared-utilities.md](shared-utilities.md) for helper contracts and [data-parsing.md](data-parsing.md) / [fmp-integration.md](fmp-integration.md) for parsing edge cases those helpers rely on.

## What NOT to unit-test

- NEVER unit-test EF Core, `AppDbContext`, repositories, migrations, or real SQL with mocks — that is Integration.Tests territory (Testcontainers Postgres), currently **deferred**. Do not stub `DbSet`/`IQueryable`. See [../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) and [database.md](database.md).
- Do NOT test MediatR wiring, DI registration, or ASP.NET routing in a unit test — integration concern.
- Do NOT test the real FMP HTTP client or the real Anthropic client — mock the interfaces (`IFmpClient`, `IAnthropicClient`). See [../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md).
- Do NOT write "test the mock" tests (asserting only that a mock returned what you set up) — assert on the handler's decision/output.

## Naming, structure, coverage

- **One class per subject**: `EarningsSurpriseCalculatorTests`, `GetEarningsSummaryHandlerTests`.
- **Method name = `Method_Scenario_Expected`**: `SurprisePct_EstimateIsZero_ReturnsNull`, `Handle_SummaryNotUnlocked_ReturnsNull`, `LocalizeAsync_TranslationThrows_FallsBackToEnglish`.
- **AAA** — a blank line separating Arrange / Act / Assert. One behavior per test; assert one logical outcome.
- Prefer `[Theory]` + `[InlineData]` for boundary tables (rounding, code-branch matrices) over copy-pasted `[Fact]`s.
- Assert with FluentAssertions in Application.Tests: `result.Should().BeNull();`, `dto.RevenueYoyGrowth.Should().Be(25.00m);`.
- Edge cases are MANDATORY, not optional: null/empty, boundary (0, negative, ±1% match window), not-found (repo returns null), insufficient-tokens (402 path on generate commands), fail-open translation, **cache-hit vs generate** for both localization and AI summary flows.

## Example — handler test with a mocked repo

Grounded in `GetEarningsSummaryHandler` ([../../src/MarketPal.Application/Ai/Queries/GetEarningsSummary/GetEarningsSummaryHandler.cs](../../src/MarketPal.Application/Ai/Queries/GetEarningsSummary/GetEarningsSummaryHandler.cs)). Note the "not-found" branch returns `null` via a result flag/`null` DTO — handlers do NOT throw for not-found (see [../../src/MarketPal.Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md)).

```csharp
using FluentAssertions;
using MarketPal.Application.Ai.Queries.GetEarningsSummary;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Market;
using Moq;

namespace MarketPal.Application.Tests.Ai.Queries.GetEarningsSummary;

public class GetEarningsSummaryHandlerTests
{
    private readonly Mock<IEarningsCalendarRepository> _earnings = new();
    private readonly Mock<IAiSummaryRepository> _summaries = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISummaryLocalizer> _localizer = new();

    private GetEarningsSummaryHandler CreateHandler() =>
        new(_earnings.Object, _summaries.Object, _users.Object, _localizer.Object);

    [Fact]
    public async Task Handle_EarningsEventNotFound_ReturnsNull()
    {
        // Arrange
        var query = new GetEarningsSummaryQuery(UserId: Guid.NewGuid(), EarningsId: Guid.NewGuid());
        _earnings.Setup(r => r.GetByIdWithStockAsync(query.EarningsId, It.IsAny<CancellationToken>()))
                 .ReturnsAsync((EarningsCalendar?)null);

        // Act
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
        _summaries.Verify(r => r.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                          Times.Never);
    }

    [Fact]
    public async Task Handle_SummaryExistsButNotUnlocked_ReturnsNull()
    {
        // Arrange
        var query = new GetEarningsSummaryQuery(UserId: Guid.NewGuid(), EarningsId: Guid.NewGuid());
        var earnings = new EarningsCalendar { StockId = Guid.NewGuid(), Date = new DateOnly(2026, 1, 30) };
        _earnings.Setup(r => r.GetByIdWithStockAsync(query.EarningsId, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(earnings);
        _summaries.Setup(r => r.FindAsync(AiSummaryTypes.Earnings, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new AiSummary { Id = Guid.NewGuid() });
        _summaries.Setup(r => r.IsUnlockedAsync(query.UserId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(false);

        // Act
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
        _localizer.Verify(l => l.LocalizeAsync<EarningsSummaryContentDto>(
            It.IsAny<AiSummary>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
```

Adjust constructor shapes (`EarningsCalendar`, `AiSummary`) to the real entities if they use positional/required members — the point is: construct handler with `*.Object` mocks, set up only the interface methods the branch under test hits, `Verify(..., Times.Never)` the methods it must NOT reach.

## Build & CI gate

- The solution builds with **0 warnings, 0 errors**. A test PR that introduces a warning fails review. Run `dotnet build` before `dotnet test`; treat warnings as blocking.
- Run the suite with `dotnet test` from the solution root.
- Test code obeys the same layer rules as production: `MarketPal.Application.Tests` references only `MarketPal.Application`; it MUST NOT pull in `MarketPal.Infrastructure` or EF Core. (See [architecture.md](architecture.md).)

## Commit style (project-wide)

Commit messages are clean single-line: `Feature add - handler tests for GetEarningsSummary`, `Refactor - ...`, `Docs - ...`. NEVER add a Claude signature or `Co-Authored-By` line. See [feature-workflow.md](feature-workflow.md) and [code-review.md](code-review.md).
