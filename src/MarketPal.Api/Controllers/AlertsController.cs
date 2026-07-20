using System.Security.Claims;
using MarketPal.Application.Alerts.Commands.CreateMetricAlert;
using MarketPal.Application.Alerts.Commands.CreateReportAlert;
using MarketPal.Application.Alerts.Commands.DeleteAlert;
using MarketPal.Application.Alerts.Commands.UpdateAlert;
using MarketPal.Application.Alerts.Dtos;
using MarketPal.Application.Alerts.Queries.GetAlert;
using MarketPal.Application.Alerts.Queries.GetAlertFires;
using MarketPal.Application.Alerts.Queries.GetAlertMetricCatalog;
using MarketPal.Application.Alerts.Queries.GetAlerts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("alerts")]
public class AlertsController(ISender sender) : ControllerBase
{
    private const int DefaultFiresLimit = 20;
    private const int MaxFiresLimit = 100;

    [HttpGet]
    [ProducesResponseType(typeof(List<AlertDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetAlertsQuery(userId), ct);
        return Ok(result);
    }

    /// <summary>The allow-list of alertable metrics (grouped by source) for the metric-alert picker.</summary>
    [HttpGet("metrics")]
    [ProducesResponseType(typeof(List<AlertMetricGroup>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMetricCatalog(CancellationToken ct)
    {
        var result = await sender.Send(new GetAlertMetricCatalogQuery(), ct);
        return Ok(result);
    }

    /// <summary>The caller's notification history — fired alerts, newest first, paged.</summary>
    [HttpGet("fires")]
    [ProducesResponseType(typeof(GetAlertFiresResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetFires([FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        // Clamp the page too: an unbounded page number would overflow (pageNumber-1)*pageSize to a
        // negative OFFSET → a Postgres error / 500 from attacker-controlled input.
        var pageNumber = Math.Clamp(page ?? 1, 1, int.MaxValue / MaxFiresLimit);
        var pageSize = Math.Clamp(limit ?? DefaultFiresLimit, 1, MaxFiresLimit);

        var result = await sender.Send(
            new GetAlertFiresQuery(userId, (pageNumber - 1) * pageSize, pageSize), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetAlertQuery(userId, id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("metric")]
    [ProducesResponseType(typeof(CreateAlertResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMetric([FromBody] CreateMetricAlertRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new CreateMetricAlertCommand(
            userId,
            body.Ticker ?? string.Empty,
            body.MetricName ?? string.Empty,
            body.Operator ?? string.Empty,
            body.ThresholdValue,
            body.Frequency ?? string.Empty,
            body.DeliveryChannels,
            body.Name), ct);

        return result.Outcome switch
        {
            CreateMetricAlertOutcome.Created => Created(string.Empty, new CreateAlertResponse(result.AlertId, result.CreatedDisabled)),
            CreateMetricAlertOutcome.InvalidInput => BadRequest(result.Error),
            CreateMetricAlertOutcome.ChannelNotLinked => BadRequest(result.Error),
            CreateMetricAlertOutcome.DuplicateName => Conflict(result.Error),
            CreateMetricAlertOutcome.DuplicateRule => Conflict(result.Error),
            CreateMetricAlertOutcome.LimitReached => Conflict(result.Error),
            _ => StatusCode(500)
        };
    }

    [HttpPost("report")]
    [ProducesResponseType(typeof(CreateAlertResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportAlertRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new CreateReportAlertCommand(
            userId,
            body.Ticker ?? string.Empty,
            body.EventType ?? string.Empty,
            body.DeliveryChannels,
            body.Name,
            body.GenerateAiSummary ?? true), ct);

        return result.Outcome switch
        {
            CreateReportAlertOutcome.Created => Created(string.Empty, new CreateAlertResponse(result.AlertId, result.CreatedDisabled)),
            CreateReportAlertOutcome.InvalidInput => BadRequest(result.Error),
            CreateReportAlertOutcome.ChannelNotLinked => BadRequest(result.Error),
            CreateReportAlertOutcome.DuplicateName => Conflict(result.Error),
            CreateReportAlertOutcome.DuplicateRule => Conflict(result.Error),
            CreateReportAlertOutcome.LimitReached => Conflict(result.Error),
            _ => StatusCode(500)
        };
    }

    /// <summary>Updates editable fields (name / enabled / delivery channels / AI-summary toggle). The rule itself is immutable.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAlertRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new UpdateAlertCommand(
            userId, id, body.Name, body.IsEnabled, body.DeliveryChannels, body.GenerateAiSummary), ct);

        return result.Outcome switch
        {
            UpdateAlertOutcome.Updated => Ok(result.Alert),
            UpdateAlertOutcome.NotFound => NotFound(),
            UpdateAlertOutcome.InvalidInput => BadRequest(result.Error),
            UpdateAlertOutcome.ChannelNotLinked => BadRequest(result.Error),
            UpdateAlertOutcome.DuplicateName => Conflict(result.Error),
            UpdateAlertOutcome.EnabledLimitReached => Conflict(result.Error),
            _ => StatusCode(500)
        };
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new DeleteAlertCommand(userId, id), ct);
        return result.Deleted ? NoContent() : NotFound();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record CreateMetricAlertRequest(
    string? Ticker,
    string? MetricName,
    string? Operator,
    decimal ThresholdValue,
    string? Frequency,
    List<string>? DeliveryChannels,
    string? Name);

public record CreateReportAlertRequest(
    string? Ticker,
    string? EventType,
    List<string>? DeliveryChannels,
    string? Name,
    // Optional; defaults to true. Whether delivered earnings/insider notifications include an AI summary.
    bool? GenerateAiSummary);

public record UpdateAlertRequest(
    string? Name, bool? IsEnabled, List<string>? DeliveryChannels, bool? GenerateAiSummary);

/// <summary>createdDisabled = true when the alert was saved but left OFF because the user is at their
/// plan's active-alert limit (they can enable it after upgrading / freeing a slot).</summary>
public record CreateAlertResponse(Guid? Id, bool CreatedDisabled = false);
