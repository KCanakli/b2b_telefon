using System.Globalization;
using B2B.Application.Admin;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class AdminDashboardService(IB2BDbContext db) : IAdminDashboardService
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        int totalProducts = await db.Products.AsNoTracking().CountAsync(ct);
        int activeProducts = await db.Products.AsNoTracking().CountAsync(p => p.IsActive, ct);

        int totalDealers = await db.Dealers.AsNoTracking().CountAsync(ct);
        int activeDealers = await db.Dealers.AsNoTracking().CountAsync(d => d.IsActive, ct);

        var orderSnapshots = await db.Orders
            .AsNoTracking()
            .Select(o => new
            {
                o.Status,
                o.TotalAmount,
                o.CreatedAt
            })
            .ToListAsync(ct);

        Dictionary<OrderStatus, (int Count, decimal Amount)> statusTotals =
            OrderStatusHelper.AllStatuses.ToDictionary(s => s, _ => (0, 0m));

        foreach (var item in orderSnapshots)
        {
            if (statusTotals.TryGetValue(item.Status, out var current))
            {
                statusTotals[item.Status] = (current.Count + 1, current.Amount + item.TotalAmount);
            }
        }

        IReadOnlyList<OrderStatusStatDto> distribution = OrderStatusHelper.AllStatuses
            .Select(status =>
            {
                var (count, amount) = statusTotals[status];
                return new OrderStatusStatDto(
                    (int)status,
                    OrderStatusHelper.GetKey(status),
                    OrderStatusHelper.GetLabel(status),
                    count,
                    amount);
            })
            .ToList();

        decimal totalOrderAmount = orderSnapshots
            .Where(o => o.Status != OrderStatus.Cancelled)
            .Sum(o => o.TotalAmount);

        decimal completedOrderAmount = statusTotals[OrderStatus.Completed].Amount;

        DateTime todayUtc = DateTime.UtcNow.Date;
        DateTime startDate = todayUtc.AddDays(-13);

        var dailyGrouped = orderSnapshots
            .Where(o => o.Status != OrderStatus.Cancelled && o.CreatedAt.Date >= startDate && o.CreatedAt.Date <= todayUtc)
            .GroupBy(o => o.CreatedAt.Date)
            .ToDictionary(
                g => g.Key,
                g => (Count: g.Count(), Amount: g.Sum(x => x.TotalAmount)));

        var dailySalesTrend = new List<SalesTrendPointDto>(14);
        for (int i = 0; i < 14; i++)
        {
            DateTime day = startDate.AddDays(i);
            dailyGrouped.TryGetValue(day, out var stat);
            dailySalesTrend.Add(new SalesTrendPointDto(
                day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                day.ToString("d MMM", TrCulture),
                stat.Count,
                stat.Amount));
        }

        var recentRaw = await db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Take(10)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                DealerCompanyName = o.Dealer.CompanyName,
                o.Status,
                ItemCount = o.Items.Count,
                o.TotalAmount,
                o.CreatedAt,
                CargoCompanyName = o.Shipment != null ? o.Shipment.CargoCompany.Name : null,
                TrackingNumber = o.Shipment != null ? o.Shipment.TrackingNumber : null
            })
            .ToListAsync(ct);

        IReadOnlyList<RecentOrderDto> recentOrders = recentRaw
            .Select(r => new RecentOrderDto(
                r.Id,
                r.OrderNumber,
                r.DealerCompanyName,
                (int)r.Status,
                OrderStatusHelper.GetLabel(r.Status),
                r.ItemCount,
                r.TotalAmount,
                r.CreatedAt,
                r.CargoCompanyName,
                r.TrackingNumber))
            .ToList();

        return new AdminDashboardDto(
            TotalProducts: totalProducts,
            ActiveProducts: activeProducts,
            TotalDealers: totalDealers,
            ActiveDealers: activeDealers,
            NewOrders: statusTotals[OrderStatus.New].Count,
            PendingApprovalOrders: statusTotals[OrderStatus.PendingApproval].Count,
            ApprovedOrders: statusTotals[OrderStatus.Approved].Count,
            PreparingOrders: statusTotals[OrderStatus.Preparing].Count,
            ShippedOrders: statusTotals[OrderStatus.Shipped].Count,
            CompletedOrders: statusTotals[OrderStatus.Completed].Count,
            CancelledOrders: statusTotals[OrderStatus.Cancelled].Count,
            TotalOrderAmount: totalOrderAmount,
            CompletedOrderAmount: completedOrderAmount,
            StatusDistribution: distribution,
            DailySalesTrend: dailySalesTrend,
            RecentOrders: recentOrders);
    }
}
