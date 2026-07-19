using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Application.DataImport.Commands.ImportSymbolChanges;
using MarketPal.Domain.Market;
using Microsoft.Extensions.Logging;
using Moq;

namespace MarketPal.Application.Tests.DataImport.Commands.ImportSymbolChanges;

public class ImportSymbolChangesHandlerTests
{
    private readonly Mock<IFmpClient> _fmp = new();
    private readonly Mock<ISymbolChangeRepository> _repo = new();

    private ImportSymbolChangesHandler CreateHandler() =>
        new(_fmp.Object, _repo.Object, new Mock<ILogger<ImportSymbolChangesHandler>>().Object);

    private void SetupFetch(params FmpSymbolChangeItemData[] items) =>
        _fmp.Setup(f => f.GetSymbolChangeListAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items.ToList());

    private void SetupExisting(params (string Old, string New)[] pairs) =>
        _repo.Setup(r => r.GetExistingPairsAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(pairs.Select(p => (p.Old, p.New)).ToHashSet());

    private static FmpSymbolChangeItemData Change(string old, string @new, DateOnly? date = null) =>
        new(date ?? new DateOnly(2025, 1, 1), $"{@new} Inc", old, @new);

    [Fact]
    public async Task Handle_AllPairsNew_InsertsEveryRow()
    {
        SetupFetch(Change("ZI", "GTM"), Change("FB", "META"));
        SetupExisting();

        List<SymbolChange>? added = null;
        _repo.Setup(r => r.AddRange(It.IsAny<List<SymbolChange>>()))
             .Callback<List<SymbolChange>>(e => added = e);

        var result = await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        result.Fetched.Should().Be(2);
        result.Inserted.Should().Be(2);
        added.Should().HaveCount(2);
        added.Should().ContainSingle(s => s.OldSymbol == "ZI" && s.NewSymbol == "GTM");
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_PairAlreadyPersisted_SkipsIt()
    {
        SetupFetch(Change("ZI", "GTM"), Change("FB", "META"));
        SetupExisting(("ZI", "GTM"));

        List<SymbolChange>? added = null;
        _repo.Setup(r => r.AddRange(It.IsAny<List<SymbolChange>>()))
             .Callback<List<SymbolChange>>(e => added = e);

        var result = await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        result.Fetched.Should().Be(2);
        result.Inserted.Should().Be(1);
        added.Should().ContainSingle(s => s.OldSymbol == "FB" && s.NewSymbol == "META");
    }

    [Fact]
    public async Task Handle_DuplicatePairWithinBatch_InsertsOnce()
    {
        SetupFetch(Change("ZI", "GTM"), Change("ZI", "GTM"));
        SetupExisting();

        List<SymbolChange>? added = null;
        _repo.Setup(r => r.AddRange(It.IsAny<List<SymbolChange>>()))
             .Callback<List<SymbolChange>>(e => added = e);

        var result = await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        result.Inserted.Should().Be(1);
        added.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_NothingNew_DoesNotSave()
    {
        SetupFetch(Change("ZI", "GTM"));
        SetupExisting(("ZI", "GTM"));

        var result = await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        result.Inserted.Should().Be(0);
        _repo.Verify(r => r.AddRange(It.IsAny<List<SymbolChange>>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_FmpReturnsEmpty_ShortCircuits()
    {
        SetupFetch();

        var result = await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        result.Fetched.Should().Be(0);
        result.Inserted.Should().Be(0);
        _repo.Verify(r => r.GetExistingPairsAsync(It.IsAny<CancellationToken>()), Times.Never);
        _repo.Verify(r => r.AddRange(It.IsAny<List<SymbolChange>>()), Times.Never);
    }

    [Fact]
    public async Task Handle_PassesRequestedLimitToFmp()
    {
        SetupFetch(Change("ZI", "GTM"));
        SetupExisting();

        await CreateHandler().Handle(new ImportSymbolChangesCommand(123), CancellationToken.None);

        _fmp.Verify(f => f.GetSymbolChangeListAsync(123, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DefaultCommand_UsesDefaultLimit10000()
    {
        SetupFetch(Change("ZI", "GTM"));
        SetupExisting();

        await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        _fmp.Verify(f => f.GetSymbolChangeListAsync(10000, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DefaultDate_StoredAsNull()
    {
        SetupFetch(new FmpSymbolChangeItemData(default, "GTM Inc", "ZI", "GTM"));
        SetupExisting();

        List<SymbolChange>? added = null;
        _repo.Setup(r => r.AddRange(It.IsAny<List<SymbolChange>>()))
             .Callback<List<SymbolChange>>(e => added = e);

        await CreateHandler().Handle(new ImportSymbolChangesCommand(), CancellationToken.None);

        added!.Single().Date.Should().BeNull();
    }
}
