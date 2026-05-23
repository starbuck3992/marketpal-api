namespace MarketPal.Application.Tokens.Dtos;

public record TokenBalanceDto(
    int Balance,
    int MonthlyAllocation,
    DateTime? ResetsAt);
