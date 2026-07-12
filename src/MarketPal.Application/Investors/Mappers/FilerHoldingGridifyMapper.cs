using Gridify;
using MarketPal.Domain.Investors;

namespace MarketPal.Application.Investors.Mappers;

public class FilerHoldingGridifyMapper : GridifyMapper<FilerHolding>
{
    public FilerHoldingGridifyMapper()
    {
        AddMap("year", h => h.Year);
        AddMap("quarter", h => h.Quarter);
        AddMap("symbol", h => h.Symbol!);
        AddMap("ticker", h => h.Symbol!);
        AddMap("cusip", h => h.Cusip);
        AddMap("nameOfIssuer", h => h.NameOfIssuer);
        AddMap("shares", h => h.Shares);
        AddMap("valueUsd", h => h.ValueUsd);
        AddMap("snapshotValueUsd", h => h.ValueUsd);
        AddMap("weightPct", h => h.WeightPct);
        AddMap("lastWeightPct", h => h.LastWeightPct!);
        AddMap("changeInWeightPct", h => h.ChangeInWeightPct!);
        AddMap("avgPricePaid", h => h.AvgPricePaid!);
        AddMap("ownershipPct", h => h.OwnershipPct!);
        AddMap("changeInOwnershipPct", h => h.ChangeInOwnershipPct!);
        AddMap("sharesDelta", h => h.SharesDelta!);
        AddMap("action", h => h.Action!);
        AddMap("isNew", h => h.IsNew!);
        AddMap("isSoldOut", h => h.IsSoldOut!);
        AddMap("firstAddedQuarter", h => h.FirstAddedQuarter!);
        AddMap("holdingPeriodQuarters", h => h.HoldingPeriodQuarters!);
        AddMap("putCallShare", h => h.PutCallShare);
        AddMap("industry", h => h.Stock!.Industry);
        AddMap("sector", h => h.Stock!.Sector);
        AddMap("exchange", h => h.Stock!.Exchange);
        AddMap("currentPrice", h => h.Stock!.Quote!.Price);
    }
}
