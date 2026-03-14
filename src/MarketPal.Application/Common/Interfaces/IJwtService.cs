namespace MarketPal.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateToken(Guid userId, string discordId, string tier);
}
