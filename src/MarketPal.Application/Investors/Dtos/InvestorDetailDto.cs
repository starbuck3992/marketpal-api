namespace MarketPal.Application.Investors.Dtos;

public record InvestorDetailDto(
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName,
    string? Style,
    string? StyleLabel,
    string? Bio,
    string? BioCs,
    decimal? AssetsUnderManagement,
    QuarterDto? LatestQuarter,
    int? HoldingsCount,
    int? OptionsCount,
    List<RelatedPersonDto> OtherPersons);
