using MediatR;

namespace MarketPal.Application.Dashboard.Commands.UnmarkDashboardItemsRead;

/// <summary>Clears the read marker on dashboard items (mark-as-unread) for the user.</summary>
public record UnmarkDashboardItemsReadCommand(Guid UserId, string ItemType, IReadOnlyList<Guid> ItemIds)
    : IRequest<UnmarkDashboardItemsReadResult>;

/// <summary><see cref="UnmarkedCount"/> = how many read markers were removed.</summary>
public record UnmarkDashboardItemsReadResult(int UnmarkedCount);
