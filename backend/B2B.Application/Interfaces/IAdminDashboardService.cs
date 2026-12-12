using B2B.Application.Admin;

namespace B2B.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default);
}
