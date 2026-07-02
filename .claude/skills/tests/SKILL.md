---
name: tests
description: Write unit tests for the work on the current branch following docs/principles/testing.md — MediatR handlers with mocked repos, pure helpers/calculators, and edge cases (xUnit + FluentAssertions + Moq). Use when the user types /tests or asks to add/write unit tests for the change in progress.
---

# /tests — unit tests for the current change

Add xUnit unit tests for the code changed on the current branch, per [`docs/principles/testing.md`](../../../docs/principles/testing.md).

## Step 1 — Read the rules + scope the diff
- Read `docs/principles/testing.md` (framework, what to test, naming, structure, mocking).
- `git diff development...HEAD --stat` to see what changed. Identify the units that MUST be covered:
  - new/changed **MediatR handlers** — mock every injected repo/client interface (Moq); assert the branch/flag decisions (not-found, invalid, insufficient-tokens, cache-hit vs generate, refund-on-failure, fail-open, etc.)
  - pure **helpers/calculators/classifiers** (e.g. `EarningsSurpriseCalculator`, `InsiderTradeClassifier`, `YoyGrowthCalculator`, `PropertyFilter`, `FinancialStatementHasher`, `SummaryLocalizer`)
- Do NOT unit-test EF/DB or controllers — that's integration territory (deferred).

## Step 2 — Write the tests
- Stack (already referenced in the csproj): **xUnit 2.9.3 + FluentAssertions 8.8.0 + Moq 4.20.72**. Don't add other frameworks.
- Location: mirror the source path under `tests/MarketPal.Application.Tests/` (handlers, Common helpers) or `tests/MarketPal.Domain.Tests/` (domain logic).
- Convention: `Method_Scenario_Expected` names; Arrange-Act-Assert; one behavior per test; `[Theory]/[InlineData]` for input matrices; assert with FluentAssertions.
- Cover the edge cases the doc calls out (null/empty/boundary, divide-by-zero guards, verbatim code-field preservation, `Times.Never`/`Times.Once` on mocked side-effects).
- The FIRST time you add a real test to a project, delete its placeholder `UnitTest1.cs`.

## Step 3 — Run + stay green
`dotnet test` from the solution root. All tests pass; build stays **0 warnings / 0 errors**. If a test fails because it caught a real bug (not a bad test), stop and flag it rather than bending the test.

## Step 4 — Commit
Commit the tests with a clean single-line message (`Feature add - unit tests for <area>`). **NEVER** a Claude signature or `Co-Authored-By` line.
