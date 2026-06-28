namespace MarketPal.Application.Common.Models;

public record StockDetailDto (
    Guid Id,
    string Ticker,
    string Name,
    string Exchange,
    string ExchangeFullName,
    string Currency,
    string Sector,
    string Industry,
    string Country,
    string? Cik,
    string? Isin,
    string? Cusip,
    string? LogoUrl,
    bool IsEtf,
    bool IsAdr,
    bool IsFund,
    bool IsActive,
    // Quote
    decimal? Price,
    decimal? Change,
    decimal? ChangePct,
    decimal? MarketCap,
    // Profile
    // Localized to the caller's language preference: English ("en") returns the canonical
    // Description; Czech ("cs") returns the lazily-translated Czech text (falls back to English
    // if translation isn't available yet).
    string? Description,
    string? Ceo,
    string? Website,
    int? Employees
);