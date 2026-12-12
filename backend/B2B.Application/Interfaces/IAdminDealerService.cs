using B2B.Application.Admin;

namespace B2B.Application.Interfaces;

public interface IAdminDealerService
{
    Task<IReadOnlyList<AdminDealerDto>> GetDealersAsync(
        string? search,
        bool? isActive,
        CancellationToken ct = default);

    Task<AdminDealerDto> CreateDealerAsync(
        CreateDealerRequest request,
        CancellationToken ct = default);

    Task<AdminDealerDto> UpdateDealerAsync(
        Guid dealerId,
        UpdateDealerRequest request,
        CancellationToken ct = default);

    Task<AdminDealerDto> SetDealerStatusAsync(
        Guid dealerId,
        bool isActive,
        CancellationToken ct = default);
}
