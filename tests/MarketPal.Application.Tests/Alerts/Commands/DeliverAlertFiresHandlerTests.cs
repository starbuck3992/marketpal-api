using FluentAssertions;
using MarketPal.Application.Ai;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Alerts.Commands.DeliverAlertFires;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Alerts;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Financials;
using Microsoft.Extensions.Logging;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class DeliverAlertFiresHandlerTests
{
    private readonly Mock<IAlertFireRepository> _fires = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IEmailSender> _email = new();
    private readonly Mock<IDiscordNotifier> _discord = new();
    private readonly Mock<IEarningsCalendarRepository> _earnings = new();
    private readonly Mock<IInsiderTradeRepository> _insiderTrades = new();
    private readonly Mock<IAiSummaryRepository> _summaries = new();
    private readonly Mock<IEarningsSummaryGenerator> _generator = new();
    private readonly Mock<IInsiderSummaryGenerator> _insiderGenerator = new();
    private readonly Mock<ISummaryLocalizer> _localizer = new();

    private readonly List<(Guid FireId, AlertFireStatus Status, int Attempts, DateTime? NextAt, string? Error)> _applied = [];

    public DeliverAlertFiresHandlerTests()
    {
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<AlertFire>());
        _fires.Setup(f => f.ApplyDeliveryStateAsync(It.IsAny<Guid>(), It.IsAny<AlertFireStatus>(), It.IsAny<int>(),
                  It.IsAny<DateTime?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
              .Callback<Guid, AlertFireStatus, int, DateTime?, string?, CancellationToken>(
                  (id, status, attempts, next, error, _) => _applied.Add((id, status, attempts, next, error)))
              .Returns(Task.CompletedTask);
        _fires.Setup(f => f.TryClaimForDeliveryAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<DateTime>(),
                  It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(true);
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<DeliveryRecipient>());
        _email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(DeliveryAttempt.Ok);
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Ok);
        _earnings.Setup(e => e.GetByStockAndDateAsync(It.IsAny<Guid>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync((EarningsCalendar?)null);
        _summaries.Setup(s => s.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync((AiSummary?)null);
    }

    private DeliverAlertFiresHandler CreateHandler() => new(
        _fires.Object, _users.Object, _email.Object, _discord.Object,
        _earnings.Object, _insiderTrades.Object, _summaries.Object, _generator.Object,
        _insiderGenerator.Object, _localizer.Object,
        Mock.Of<ILogger<DeliverAlertFiresHandler>>());

    private static DeliveryRecipient UserWith(Guid id, string? email, string? discordId) =>
        new(id, email, discordId, UserLanguages.English);

    private static AlertFire FireFor(Alert alert, string channels, int attemptCount = 0, string? firedForPeriod = "FY-2025") =>
        new()
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = alert.UserId,
            EventKey = $"metric:{alert.Id}:2025:FY",
            DeliveryChannelsSnapshot = channels,
            AttemptCount = attemptCount,
            ObservedValue = 2m,
            ThresholdValueAtFire = 1m,
            FiredForPeriod = firedForPeriod,
            TriggeredAt = DateTime.UtcNow
        };

    private AlertFire SetupSingleFire(string channels, string? email = "u@x.io", string? discordId = "111", int attemptCount = 0)
    {
        var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
        var fire = FireFor(alert, channels, attemptCount);
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<AlertFire> { fire });
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<DeliveryRecipient> { UserWith(alert.UserId, email, discordId) });
        return fire;
    }

    [Fact]
    public async Task Handle_NoDueFires_DoesNothing()
    {
        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Should().Be(new DeliverAlertFiresResult(0, 0, 0));
        _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _fires.Verify(f => f.ApplyDeliveryStateAsync(It.IsAny<Guid>(), It.IsAny<AlertFireStatus>(), It.IsAny<int>(), It.IsAny<DateTime?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_BothChannelsDeliver_MarksSentWithNoError()
    {
        var fire = SetupSingleFire("Email,Discord");

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _applied.Should().ContainSingle();
        _applied[0].Should().Be((fire.Id, AlertFireStatus.Sent, 1, (DateTime?)null, (string?)null));
    }

    [Fact]
    public async Task Handle_EmailUsesAttemptScopedIdempotencyKey()
    {
        var fire = SetupSingleFire("Email", attemptCount: 2);

        await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        // Same attempt replays with the same key (crash-safe); a genuine retry gets a fresh key.
        _email.Verify(e => e.SendAsync(
            "u@x.io", It.IsAny<string>(), It.IsAny<string>(), $"fire-{fire.Id}-a2", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_OneChannelSentOtherTransient_MarksSentAndDoesNotRetry()
    {
        var fire = SetupSingleFire("Email,Discord");
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Transient("Discord send HTTP 429"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        // Retrying would double-send the delivered email — partial success is final.
        result.Sent.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Sent);
        _applied[0].NextAt.Should().BeNull();
        _applied[0].Error.Should().Contain("429");
    }

    [Fact]
    public async Task Handle_AllTransient_SchedulesBackoffRetry()
    {
        var fire = SetupSingleFire("Discord", email: null);
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Transient("Discord send HTTP 500"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Retried.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Pending);
        _applied[0].Attempts.Should().Be(1);
        _applied[0].NextAt.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(5), TimeSpan.FromSeconds(30)); // 5min × 2⁰
    }

    [Fact]
    public async Task Handle_TransientAtMaxAttempts_MarksFailed()
    {
        SetupSingleFire("Discord", email: null, attemptCount: 4); // this run = attempt 5 of 5
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Transient("Discord send HTTP 500"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Failed.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Failed);
        _applied[0].Attempts.Should().Be(5);
    }

    [Fact]
    public async Task Handle_PermanentFailureOnly_MarksFailedWithoutRetry()
    {
        SetupSingleFire("Discord", email: null);
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Permanent("Discord create-DM HTTP 403"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Failed.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Failed);
        _applied[0].Error.Should().Contain("403");
    }

    [Fact]
    public async Task Handle_ChannelNotLinked_SkipsItAndDeliversTheOther()
    {
        SetupSingleFire("Email,Discord", discordId: null);

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _discord.Verify(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        _applied[0].Status.Should().Be(AlertFireStatus.Sent);
        _applied[0].Error.Should().Contain("Discord not connected");
    }

    [Fact]
    public async Task Handle_NoDeliverableChannel_MarksFailed()
    {
        SetupSingleFire("Email,Discord", email: null, discordId: null);

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Failed.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Failed);
        _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_UserMissing_MarksFailed()
    {
        var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<AlertFire> { FireFor(alert, "Email") });
        // users lookup returns nobody

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Failed.Should().Be(1);
        _applied[0].Error.Should().Be("user not found");
    }

    [Fact]
    public async Task Handle_ClaimLost_SkipsFireWithoutSending()
    {
        SetupSingleFire("Email,Discord");
        _fires.Setup(f => f.TryClaimForDeliveryAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<DateTime>(),
                  It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(false); // another overlapping execution owns this fire

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Should().Be(new DeliverAlertFiresResult(0, 0, 0));
        _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _discord.Verify(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        _fires.Verify(f => f.ApplyDeliveryStateAsync(It.IsAny<Guid>(), It.IsAny<AlertFireStatus>(), It.IsAny<int>(), It.IsAny<DateTime?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DiscordRateLimited_StopsHittingDiscordForRestOfBatch()
    {
        var fireList = new List<AlertFire>();
        var recipientList = new List<DeliveryRecipient>();
        for (var i = 0; i < 2; i++)
        {
            var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
            fireList.Add(FireFor(alert, "Discord"));
            recipientList.Add(UserWith(alert.UserId, null, "d" + i));
        }
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(fireList);
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(recipientList);
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.RateLimit("Discord send HTTP 429"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        // First fire hits the 429; the drain must not call Discord again this run.
        _discord.Verify(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        result.Retried.Should().Be(2); // both deferred to the next run
    }

    [Fact]
    public async Task Handle_AllSendsFailAcrossBatch_ThrowsAfterPersistingEveryFire()
    {
        // 3 fires × 2 channels = 6 real attempts, all failing → systemic outage must page ops,
        // but only AFTER each fire's state landed.
        var fireList = new List<AlertFire>();
        var recipientList = new List<DeliveryRecipient>();
        for (var i = 0; i < 3; i++)
        {
            var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
            fireList.Add(FireFor(alert, "Email,Discord"));
            recipientList.Add(UserWith(alert.UserId, "u@x.io", "111"));
        }
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(fireList);
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(recipientList);
        _email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(DeliveryAttempt.Transient("Resend HTTP 500"));
        _discord.Setup(d => d.SendDirectMessageAsync(It.IsAny<string>(), It.IsAny<DiscordDmMessage>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(DeliveryAttempt.Transient("Discord send HTTP 500"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None));

        _applied.Should().HaveCount(3); // every fire's retry state persisted before the throw
    }

    // ── earnings enrichment ────────────────────────────────────────────────

    private (AlertFire Fire, EarningsCalendar Earnings) SetupEarningsFire()
    {
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
        var fire = FireFor(alert, "Email", firedForPeriod: "2026-02-01");
        fire.ObservedValue = null;
        fire.ThresholdValueAtFire = null;
        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<AlertFire> { fire });
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<DeliveryRecipient> { UserWith(alert.UserId, "u@x.io", null) });

        var earnings = new EarningsCalendar
        {
            Id = Guid.NewGuid(),
            StockId = alert.StockId,
            Date = new DateOnly(2026, 2, 1),
            EpsActual = 1.64m,
            EpsEstimated = 1.60m
        };
        _earnings.Setup(e => e.GetByStockAndDateAsync(alert.StockId, earnings.Date, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(earnings);
        _localizer.Setup(l => l.LocalizeAsync<EarningsSummaryContentDto>(It.IsAny<AiSummary>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new EarningsSummaryContentDto("AI text", [], [], [], "Neutral"));
        return (fire, earnings);
    }

    [Fact]
    public async Task Handle_EarningsFire_CachedSummary_DoesNotRegenerate()
    {
        SetupEarningsFire();
        _summaries.Setup(s => s.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new AiSummary
                  {
                      Id = Guid.NewGuid(), SummaryType = "Earnings", TargetKey = "k", Content = "{}"
                  });

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _generator.Verify(g => g.GenerateAsync(It.IsAny<EarningsCalendar>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_EarningsFire_CacheMiss_GeneratesAndPersistsSharedSummary()
    {
        var (_, earnings) = SetupEarningsFire();
        _generator.Setup(g => g.GenerateAsync(earnings, It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new EarningsSummaryContentDto("Fresh", [], [], [], "Neutral"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _summaries.Verify(s => s.AddSummary(It.Is<AiSummary>(a => a.SummaryType == "Earnings")), Times.Once);
        _summaries.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_EarningsFire_AiGenerationThrows_StillDelivers()
    {
        SetupEarningsFire();
        _generator.Setup(g => g.GenerateAsync(It.IsAny<EarningsCalendar>(), It.IsAny<CancellationToken>()))
                  .ThrowsAsync(new InvalidOperationException("model down"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        // Enrichment is a bonus — the numbers-only message must still go out.
        result.Sent.Should().Be(1);
        _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _applied[0].Status.Should().Be(AlertFireStatus.Sent);
    }

    [Fact]
    public async Task Handle_EarningsToggleOff_SkipsAiButStillDelivers()
    {
        var (fire, _) = SetupEarningsFire();
        fire.Alert.GenerateAiSummary = false;

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        // Toggle off → no AI lookup/generation (the numbers still ship).
        _generator.Verify(g => g.GenerateAsync(It.IsAny<EarningsCalendar>(), It.IsAny<CancellationToken>()), Times.Never);
        _summaries.Verify(s => s.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── insider enrichment (new) ────────────────────────────────────────────

    private (AlertFire Fire, Guid TradeId) SetupInsiderFire(bool generateAiSummary)
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), stock);
        alert.EventType = ReportEventType.Insider;
        alert.GenerateAiSummary = generateAiSummary;

        var tradeId = Guid.NewGuid();
        var fire = FireFor(alert, "Email", firedForPeriod: null);
        fire.EventKey = $"insider:{tradeId}";

        _fires.Setup(f => f.GetDuePendingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<AlertFire> { fire });
        _users.Setup(u => u.GetDeliveryRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new List<DeliveryRecipient> { UserWith(alert.UserId, "u@x.io", null) });

        var anchor = new InsiderTrade
        {
            Id = tradeId,
            StockId = stock.Id,
            Stock = stock,
            FilingDate = new DateTime(2026, 2, 2, 0, 0, 0, DateTimeKind.Utc),
            TransactionDate = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            ReportingCik = "0001", TransactionType = "P-Purchase", ReportingName = "Jane Insider",
            TypeOfOwner = "officer", AcquisitionOrDisposition = "A", DirectOrIndirect = "D",
            FormType = "4", Url = "https://sec.gov/x"
        };
        _insiderTrades.Setup(r => r.GetByIdWithStockAsync(tradeId, It.IsAny<CancellationToken>())).ReturnsAsync(anchor);
        _insiderGenerator.Setup(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                         .ReturnsAsync(new InsiderSummaryContentDto("Insider AI", [], [], [], "Neutral"));
        _localizer.Setup(l => l.LocalizeAsync<InsiderSummaryContentDto>(It.IsAny<AiSummary>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new InsiderSummaryContentDto("Insider AI", [], [], [], "Neutral"));
        return (fire, tradeId);
    }

    [Fact]
    public async Task Handle_InsiderToggleOn_ResolvesTradeFromEventKeyAndGenerates()
    {
        var (_, tradeId) = SetupInsiderFire(generateAiSummary: true);

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        // The trade id is parsed out of the fire's "insider:{id}" EventKey.
        _insiderTrades.Verify(r => r.GetByIdWithStockAsync(tradeId, It.IsAny<CancellationToken>()), Times.Once);
        _insiderGenerator.Verify(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_InsiderToggleOff_SkipsInsiderAi()
    {
        SetupInsiderFire(generateAiSummary: false);

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _insiderTrades.Verify(r => r.GetByIdWithStockAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _insiderGenerator.Verify(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InsiderAiGenerationThrows_StillDelivers()
    {
        SetupInsiderFire(generateAiSummary: true);
        _insiderGenerator.Setup(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                         .ThrowsAsync(new InvalidOperationException("model down"));

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        // Fail-soft: the base insider filing message still goes out.
        result.Sent.Should().Be(1);
        _applied[0].Status.Should().Be(AlertFireStatus.Sent);
    }

    [Fact]
    public async Task Handle_InsiderEventKeyUnparseable_SkipsAiButStillDelivers()
    {
        var (fire, _) = SetupInsiderFire(generateAiSummary: true);
        fire.EventKey = "insider:not-a-guid";

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _insiderTrades.Verify(r => r.GetByIdWithStockAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _insiderGenerator.Verify(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InsiderAnchorNotFound_StillDelivers()
    {
        var (_, tradeId) = SetupInsiderFire(generateAiSummary: true);
        _insiderTrades.Setup(r => r.GetByIdWithStockAsync(tradeId, It.IsAny<CancellationToken>())).ReturnsAsync((InsiderTrade?)null);

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _insiderGenerator.Verify(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InsiderCachedSummary_DoesNotRegenerate()
    {
        SetupInsiderFire(generateAiSummary: true);
        _summaries.Setup(s => s.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new AiSummary { Id = Guid.NewGuid(), SummaryType = "Insider", TargetKey = "k", Content = "{}" });

        var result = await CreateHandler().Handle(new DeliverAlertFiresCommand(), CancellationToken.None);

        result.Sent.Should().Be(1);
        _insiderGenerator.Verify(g => g.GenerateAsync(It.IsAny<InsiderTrade>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
