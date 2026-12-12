using B2B.Application.Dealers;

namespace B2B.Application.Interfaces;

public interface IDealerDashboardService
{
    Task<DealerDashboardDto> GetDashboardAsync(Guid dealerId, CancellationToken ct = default);
}
