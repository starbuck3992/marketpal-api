using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.DeleteAlert;

public class DeleteAlertHandler(IAlertRepository alertRepository)
    : IRequestHandler<DeleteAlertCommand, DeleteAlertResult>
{
    public async Task<DeleteAlertResult> Handle(DeleteAlertCommand request, CancellationToken ct)
    {
        var deleted = await alertRepository.DeleteForUserAsync(request.AlertId, request.UserId, ct);
        return new DeleteAlertResult(deleted > 0);
    }
}
