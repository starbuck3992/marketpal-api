using MarketPal.Application.Common.Models;

namespace MarketPal.Application.Common.Interfaces;

public interface IFmpClient
{
    Task<List<FmpCompanyProfileData>> GetBulkCompanyProfilesAsync(int part, CancellationToken ct = default);
}