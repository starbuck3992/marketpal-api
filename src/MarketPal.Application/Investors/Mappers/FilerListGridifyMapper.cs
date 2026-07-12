using Gridify;
using MarketPal.Domain.Investors;

namespace MarketPal.Application.Investors.Mappers;

public class FilerListGridifyMapper : GridifyMapper<Filer>
{
    public FilerListGridifyMapper()
    {
        AddMap("name", f => f.Name);
        AddMap("filerName", f => f.Name);
        // The card shows the person's display name ("Larry Robbins"), which lives on
        // the related Person, not Filer.Name ("GLENVIEW CAPITAL MANAGEMENT"). Search
        // must hit it — Gridify turns this Select into a Persons.Any(Contains) filter.
        AddMap("investorName", f => f.Persons.Select(p => p.Name));
        AddMap("aum", f => f.AssetsUnderManagement!);
        AddMap("assetsUnderManagement", f => f.AssetsUnderManagement!);
        AddMap("positionsCount", f => f.Performance!.PositionsCount!);
        AddMap("perf1y", f => f.Performance!.Performance1Year!);
        AddMap("performance1Year", f => f.Performance!.Performance1Year!);
        AddMap("perf3y", f => f.Performance!.Performance3Year!);
        AddMap("perf5y", f => f.Performance!.Performance5Year!);
        AddMap("perfVsSpy1y", f => f.Performance!.PerfVsSpy1Year!);
        AddMap("turnover", f => f.Performance!.Turnover!);
        AddMap("lastQuarter", f => f.LastQuarter!);
        AddMap("isFeatured", f => f.IsFeatured);
    }
}
