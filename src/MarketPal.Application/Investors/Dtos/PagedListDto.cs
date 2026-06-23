namespace MarketPal.Application.Investors.Dtos;

public record PagedListDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);
