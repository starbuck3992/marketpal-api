using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Application.DataImport.Commands.CheckNewFilings;
using MarketPal.Application.DataImport.Commands.ImportFilerSnapshots;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class CheckNewFilingsHandlerTests
{
    private readonly Mock<IFmpClient> _fmp = new();
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IFilerFilingRepository> _filingRepo = new();
    private readonly Mock<ISender> _sender = new();

    private const string TrackedCik = "0001067983";
    private readonly Guid _trackedFilerId = Guid.NewGuid();

    private CheckNewFilingsHandler CreateHandler() =>
        new(_fmp.Object, _filerRepo.Object, _filingRepo.Object, _sender.Object,
            NullLogger<CheckNewFilingsHandler>.Instance);

    private void SetupTrackedFilers(Dictionary<string, Guid>? map = null, List<FilerFiling>? existing = null)
    {
        _filerRepo
            .Setup(r => r.GetFeaturedCikIdMapAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(map ?? new Dictionary<string, Guid> { [TrackedCik] = _trackedFilerId });
        _filingRepo
            .Setup(r => r.GetByFilerIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing ?? []);
    }

    private static FmpInstitutional13FLatestFilingData FeedRow(
        string cik, string period = "2026-03-31", string formType = "13F-HR", DateTime? accepted = null) =>
        new(cik, "SOME FUND", DateOnly.Parse(period),
            FilingDate: accepted ?? DateTime.UtcNow,
            AcceptedDate: accepted ?? DateTime.UtcNow,
            FormType: formType);

    private void SetupFeedPage(int page, List<FmpInstitutional13FLatestFilingData> rows)
    {
        _fmp
            .Setup(c => c.GetInstitutional13FLatestFilingsAsync(page, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
    }

    [Fact]
    public async Task NewFilingForTrackedFiler_IsRecordedAndSynced()
    {
        SetupTrackedFilers();
        SetupFeedPage(0,
        [
            FeedRow("0009999999"),           // untracked — ignored
            FeedRow(TrackedCik, "2026-03-31"),
        ]);
        SetupFeedPage(1, []);

        FilerFiling? added = null;
        _filingRepo.Setup(r => r.Add(It.IsAny<FilerFiling>())).Callback<FilerFiling>(f => added = f);

        var result = await CreateHandler().Handle(new CheckNewFilingsCommand(), CancellationToken.None);

        result.NewFilings.Should().Be(1);
        result.UpdatedFilings.Should().Be(0);
        result.SyncedCiks.Should().Equal(TrackedCik);

        added.Should().NotBeNull();
        added!.FilerId.Should().Be(_trackedFilerId);
        added.Year.Should().Be(2026);
        added.Quarter.Should().Be(1);
        added.FormType.Should().Be("13F-HR");

        _filingRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _sender.Verify(s => s.Send(
            It.Is<ImportFilerSnapshotsCommand>(c => c.Cik == TrackedCik),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task KnownFilingUnchanged_IsSkippedEntirely()
    {
        var accepted = DateTime.UtcNow;
        var row = FeedRow(TrackedCik, "2026-03-31", accepted: accepted);
        SetupTrackedFilers(existing:
        [
            new FilerFiling
            {
                FilerId = _trackedFilerId, Year = 2026, Quarter = 1,
                FilingDate = row.FilingDate, AcceptedDate = row.AcceptedDate, FormType = "13F-HR",
            },
        ]);
        SetupFeedPage(0, [row]);
        SetupFeedPage(1, []);

        var result = await CreateHandler().Handle(new CheckNewFilingsCommand(), CancellationToken.None);

        result.NewFilings.Should().Be(0);
        result.UpdatedFilings.Should().Be(0);
        result.SyncedCiks.Should().BeEmpty();
        _filingRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _sender.Verify(s => s.Send(It.IsAny<ImportFilerSnapshotsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Amendment_UpdatesRowAndTriggersResync()
    {
        var original = new FilerFiling
        {
            FilerId = _trackedFilerId, Year = 2026, Quarter = 1,
            FilingDate = DateTime.UtcNow.AddDays(-10), AcceptedDate = DateTime.UtcNow.AddDays(-10),
            FormType = "13F-HR",
        };
        SetupTrackedFilers(existing: [original]);
        SetupFeedPage(0, [FeedRow(TrackedCik, "2026-03-31", formType: "13F-HR/A")]);
        SetupFeedPage(1, []);

        var result = await CreateHandler().Handle(new CheckNewFilingsCommand(), CancellationToken.None);

        result.NewFilings.Should().Be(0);
        result.UpdatedFilings.Should().Be(1);
        original.FormType.Should().Be("13F-HR/A");
        result.SyncedCiks.Should().Equal(TrackedCik);
    }

    [Fact]
    public async Task BackfilledRow_EnrichedWithRealFilingDateWhenCaughtLive()
    {
        // The sync backfills filings with a null FilingDate; when CheckNewFilings
        // later catches that quarter live, it must fill the real dates in place.
        var backfilled = new FilerFiling
        {
            FilerId = _trackedFilerId, Year = 2026, Quarter = 1,
            FilingDate = null, AcceptedDate = null, FormType = "13F-HR",
        };
        SetupTrackedFilers(existing: [backfilled]);
        var accepted = DateTime.UtcNow;
        SetupFeedPage(0, [FeedRow(TrackedCik, "2026-03-31", accepted: accepted)]);
        SetupFeedPage(1, []);

        var result = await CreateHandler().Handle(new CheckNewFilingsCommand(), CancellationToken.None);

        result.NewFilings.Should().Be(0);
        result.UpdatedFilings.Should().Be(1);
        backfilled.FilingDate.Should().Be(accepted);
        backfilled.AcceptedDate.Should().Be(accepted);
    }

    [Fact]
    public async Task TriggerSyncFalse_RecordsButDoesNotSync()
    {
        SetupTrackedFilers();
        SetupFeedPage(0, [FeedRow(TrackedCik)]);
        SetupFeedPage(1, []);

        var result = await CreateHandler().Handle(
            new CheckNewFilingsCommand(TriggerSync: false), CancellationToken.None);

        result.NewFilings.Should().Be(1);
        result.SyncedCiks.Should().BeEmpty();
        _sender.Verify(s => s.Send(It.IsAny<ImportFilerSnapshotsCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StopsPagingOncePageIsOlderThanLookback()
    {
        SetupTrackedFilers();
        // Whole first page is older than the 7-day lookback → no page-1 call.
        SetupFeedPage(0, [FeedRow("0009999999", accepted: DateTime.UtcNow.AddDays(-30))]);

        await CreateHandler().Handle(new CheckNewFilingsCommand(LookbackDays: 7), CancellationToken.None);

        _fmp.Verify(c => c.GetInstitutional13FLatestFilingsAsync(0, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        _fmp.Verify(c => c.GetInstitutional13FLatestFilingsAsync(1, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OneFailedResync_DoesNotBlockOthers()
    {
        var otherCik = "0001111111";
        var otherFilerId = Guid.NewGuid();
        SetupTrackedFilers(new Dictionary<string, Guid>
        {
            [TrackedCik] = _trackedFilerId,
            [otherCik] = otherFilerId,
        });
        SetupFeedPage(0, [FeedRow(TrackedCik), FeedRow(otherCik)]);
        SetupFeedPage(1, []);

        _sender
            .Setup(s => s.Send(It.Is<ImportFilerSnapshotsCommand>(c => c.Cik == TrackedCik), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        _sender
            .Setup(s => s.Send(It.Is<ImportFilerSnapshotsCommand>(c => c.Cik == otherCik), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportFilerSnapshotsResult(true, 0, 0, 0, 0, 0, 0, true, 0));

        var result = await CreateHandler().Handle(new CheckNewFilingsCommand(), CancellationToken.None);

        result.NewFilings.Should().Be(2);
        result.FailedSyncCiks.Should().Equal(TrackedCik);
        result.SyncedCiks.Should().Equal(otherCik);
    }
}
