using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Dashboard.Commands.UnmarkDashboardItemsRead;

public class UnmarkDashboardItemsReadHandler(IDashboardReadRepository readRepository)
    : IRequestHandler<UnmarkDashboardItemsReadCommand, UnmarkDashboardItemsReadResult>
{
    public async Task<UnmarkDashboardItemsReadResult> Handle(
        UnmarkDashboardItemsReadCommand request, CancellationToken ct)
    {
        var ids = request.ItemIds.Distinct().ToList();
        if (ids.Count == 0)
            return new UnmarkDashboardItemsReadResult(0);

        var removed = await readRepository.RemoveReadsAsync(request.UserId, request.ItemType, ids, ct);
        return new UnmarkDashboardItemsReadResult(removed);
    }
}
