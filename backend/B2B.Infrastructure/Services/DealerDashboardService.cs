using B2B.Application.Common;
using B2B.Application.Dealers;
using B2B.Application.Interfaces;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class DealerDashboardService(
    IB2BDbContext db,
    ICargoTrackingProvider cargoTrackingProvider) : IDealerDashboardService
{
    public async Task<DealerDashboardDto> GetDashboardAsync(Guid dealerId, CancellationToken ct = default)
    {
        Dealer? dealer = await db.Dealers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == dealerId && d.IsActive, ct);

        if (dealer is null)
        {
            throw new UnauthorizedAccessException("Aktif bayi kaydı bulunamadı.");
        }

        var orderSnapshots = await db.Orders
            .AsNoTracking()
            .Where(o => o.DealerId == dealerId)
            .Select(o => new { o.Status, o.TotalAmount })
            .ToListAsync(ct);

        int totalOrders = orderSnapshots.Count;
        int pendingOrders = orderSnapshots.Count(o =>
            o.Status is OrderStatus.New or OrderStatus.PendingApproval or OrderStatus.Approved);
        int preparingOrders = orderSnapshots.Count(o => o.Status == OrderStatus.Preparing);
        int shippedOrders = orderSnapshots.Count(o => o.Status == OrderStatus.Shipped);
        int completedOrders = orderSnapshots.Count(o => o.Status == OrderStatus.Completed);
        int cancelledOrders = orderSnapshots.Count(o => o.Status == OrderStatus.Cancelled);
        int openOrdersCount = orderSnapshots.Count(o =>
            o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled);

        decimal totalOrderAmount = orderSnapshots
            .Where(o => o.Status != OrderStatus.Cancelled)
            .Sum(o => o.TotalAmount);

        List<int> cartQuantities = await db.CartItems
            .AsNoTracking()
            .Where(ci => ci.Cart.DealerId == dealerId)
            .Select(ci => ci.Quantity)
            .ToListAsync(ct);
        int cartItemCount = cartQuantities.Sum();

        var recentRaw = await db.Orders
            .AsNoTracking()
            .Where(o => o.DealerId == dealerId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(10)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.Status,
                ItemCount = o.Items.Count,
                o.TotalAmount,
                o.CreatedAt,
                CargoCompanyName = o.Shipment != null ? o.Shipment.CargoCompany.Name : null,
                TrackingNumber = o.Shipment != null ? o.Shipment.TrackingNumber : null,
                TrackingUrlTemplate = o.Shipment != null ? o.Shipment.CargoCompany.TrackingUrlTemplate : null
            })
            .ToListAsync(ct);

        IReadOnlyList<DealerRecentOrderDto> recentOrders = recentRaw
            .Select(r =>
            {
                string? trackingUrl = (!string.IsNullOrWhiteSpace(r.TrackingNumber) && !string.IsNullOrWhiteSpace(r.TrackingUrlTemplate))
                    ? cargoTrackingProvider.BuildTrackingUrl(r.TrackingUrlTemplate, r.TrackingNumber)
                    : null;

                bool isOpen = r.Status != OrderStatus.Completed && r.Status != OrderStatus.Cancelled;

                return new DealerRecentOrderDto(
                    r.Id,
                    r.OrderNumber,
                    (int)r.Status,
                    OrderStatusHelper.GetLabel(r.Status),
                    isOpen,
                    r.ItemCount,
                    r.TotalAmount,
                    r.CreatedAt,
                    r.CargoCompanyName,
                    r.TrackingNumber,
                    trackingUrl);
            })
            .ToList();

        return new DealerDashboardDto(
            dealer.Id,
            dealer.CompanyName,
            dealer.City,
            totalOrders,
            pendingOrders,
            preparingOrders,
            shippedOrders,
            completedOrders,
            cancelledOrders,
            openOrdersCount,
            totalOrderAmount,
            cartItemCount,
            recentOrders);
    }
}
