using MediatR;

namespace MarketPal.Application.Dashboard.Commands.MarkDashboardItemsRead;

/// <summary>Marks dashboard items (an earnings/insider section) as read for the user. Idempotent.</summary>
public record MarkDashboardItemsReadCommand(Guid UserId, string ItemType, IReadOnlyList<Guid> ItemIds)
    : IRequest<MarkDashboardItemsReadResult>;

/// <summary><see cref="MarkedCount"/> = how many were newly marked (already-read ids are skipped).</summary>
public record MarkDashboardItemsReadResult(int MarkedCount);
