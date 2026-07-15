using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;

public class GetOrGenerateEarningsSummaryHandler(
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository,
    IUserRepository userRepository,
    ISummaryLocalizer localizer,
    IEarningsSummaryGenerator summaryGenerator)
    : IRequestHandler<GetOrGenerateEarningsSummaryCommand, GetOrGenerateEarningsSummaryResult>
{
    private const int Cost = TokenCosts.EarningsSummary;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GetOrGenerateEarningsSummaryResult> Handle(
        GetOrGenerateEarningsSummaryCommand request, CancellationToken ct)
    {
        // 1. The earnings event must exist. (The id is the API handle; the cache is keyed on the
        //    event's stable natural key (stockId, date), which survives import re-keying.)
        var earnings = await earningsCalendarRepository.GetByIdWithStockAsync(request.EarningsId, ct);
        if (earnings is null)
            return new GetOrGenerateEarningsSummaryResult(GetOrGenerateEarningsSummaryOutcome.NotFound);

        var language = await userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;

        var targetKey = AiSummaryTypes.EarningsTargetKey(earnings.StockId, earnings.Date);
        var existing = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct);

        // 2. Already unlocked by this user → free.
        if (existing is not null && await aiSummaryRepository.IsUnlockedAsync(request.UserId, existing.Id, ct))
            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.AlreadyUnlocked,
                await localizer.LocalizeAsync<EarningsSummaryContentDto>(existing, language, ct));

        // 3. Charge the piece price (covers both unlock-cached and generate-new).
        if (!await userRepository.TryDebitTokensAsync(request.UserId, Cost, ct))
        {
            var user = await userRepository.GetByIdAsync(request.UserId, ct);
            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.InsufficientTokens,
                CurrentBalance: user?.TokenBalance ?? 0,
                RequiredAmount: Cost);
        }

        try
        {
            var now = DateTime.UtcNow;

            // 3a. Cache hit, not yet unlocked for this user → just record the unlock (no AI cost to us).
            if (existing is not null)
            {
                aiSummaryRepository.AddUnlock(new AiSummaryUnlock
                {
                    Id = Guid.NewGuid(),
                    UserId = request.UserId,
                    AiSummaryId = existing.Id,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                await aiSummaryRepository.SaveChangesAsync(ct);

                return new GetOrGenerateEarningsSummaryResult(
                    GetOrGenerateEarningsSummaryOutcome.Unlocked,
                    await localizer.LocalizeAsync<EarningsSummaryContentDto>(existing, language, ct));
            }

            // 3b. Cache miss → gather context, call Claude, persist the shared summary + this user's unlock.
            var content = await summaryGenerator.GenerateAsync(earnings, ct);

            var summary = new AiSummary
            {
                Id = Guid.NewGuid(),
                SummaryType = AiSummaryTypes.Earnings,
                TargetKey = targetKey,
                Content = JsonSerializer.Serialize(content, JsonOptions),
                CreatedAt = now,
                UpdatedAt = now
            };
            aiSummaryRepository.AddSummary(summary);
            aiSummaryRepository.AddUnlock(new AiSummaryUnlock
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                AiSummaryId = summary.Id,
                CreatedAt = now,
                UpdatedAt = now
            });
            await aiSummaryRepository.SaveChangesAsync(ct);

            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.Generated,
                await localizer.LocalizeAsync<EarningsSummaryContentDto>(summary, language, ct));
        }
        catch
        {
            // Refund on any failure after the debit. CancellationToken.None so the refund lands
            // even if the caller cancelled. (A rare concurrent first-generation can hit the unique
            // (SummaryType, TargetKey) constraint here → that user is refunded and can retry, which
            // then takes the cache-hit path.)
            await userRepository.AddTokensAsync(request.UserId, Cost, CancellationToken.None);
            throw;
        }
    }
}
