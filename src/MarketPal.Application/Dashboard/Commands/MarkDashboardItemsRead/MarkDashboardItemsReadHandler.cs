using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Dashboard.Commands.MarkDashboardItemsRead;

public class MarkDashboardItemsReadHandler(IDashboardReadRepository readRepository)
    : IRequestHandler<MarkDashboardItemsReadCommand, MarkDashboardItemsReadResult>
{
    public async Task<MarkDashboardItemsReadResult> Handle(
        MarkDashboardItemsReadCommand request, CancellationToken ct)
    {
        var ids = request.ItemIds.Distinct().ToList();
        if (ids.Count == 0)
            return new MarkDashboardItemsReadResult(0);

        // Idempotent + race-safe upsert (ON CONFLICT DO NOTHING in the repo); returns only the newly marked.
        var marked = await readRepository.MarkReadAsync(request.UserId, request.ItemType, ids, ct);
        return new MarkDashboardItemsReadResult(marked);
    }
}
