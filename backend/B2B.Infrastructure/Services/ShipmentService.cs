using System.Globalization;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Application.Orders;
using B2B.Application.Shipments;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class ShipmentService(
    IB2BDbContext db,
    ICargoTrackingProviderResolver providerResolver,
    IOrderService orderService) : IShipmentService
{
    private static readonly CompareInfo TrCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public async Task<IReadOnlyList<CargoCompanyDto>> GetCargoCompaniesAsync(
        bool onlyActive = false,
        CancellationToken ct = default)
    {
        IQueryable<CargoCompany> q = db.CargoCompanies.AsNoTracking();
        if (onlyActive)
        {
            q = q.Where(c => c.IsActive);
        }

        return await q
            .OrderBy(c => c.Name)
            .Select(c => new CargoCompanyDto(
                c.Id,
                c.Name,
                c.ProviderCode,
                c.TrackingUrlTemplate,
                c.IsActive,
                c.Shipments.Count))
            .ToListAsync(ct);
    }

    public async Task<CargoCompanyDto> CreateCargoCompanyAsync(
        SaveCargoCompanyRequest request,
        CancellationToken ct = default)
    {
        string name = request.Name.Trim();
        string code = request.ProviderCode.Trim().ToUpperInvariant();
        string template = request.TrackingUrlTemplate.Trim();

        ValidateTrackingTemplate(template);

        if (await db.CargoCompanies.AnyAsync(c => c.Name.ToLower() == name.ToLower() || c.ProviderCode == code, ct))
        {
            throw new InvalidOperationException("Bu kargo firması adı veya sağlayıcı kodu zaten kayıtlı.");
        }

        var company = new CargoCompany
        {
            Name = name,
            ProviderCode = code,
            TrackingUrlTemplate = template,
            IsActive = request.IsActive
        };

        db.CargoCompanies.Add(company);
        await db.SaveChangesAsync(ct);

        return new CargoCompanyDto(company.Id, company.Name, company.ProviderCode, company.TrackingUrlTemplate, company.IsActive, 0);
    }

    public async Task<CargoCompanyDto> UpdateCargoCompanyAsync(
        int id,
        SaveCargoCompanyRequest request,
        CancellationToken ct = default)
    {
        CargoCompany company = await db.CargoCompanies
            .Include(c => c.Shipments)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new KeyNotFoundException("Güncellenecek kargo firması bulunamadı.");

        string name = request.Name.Trim();
        string code = request.ProviderCode.Trim().ToUpperInvariant();
        string template = request.TrackingUrlTemplate.Trim();

        ValidateTrackingTemplate(template);

        if (await db.CargoCompanies.AnyAsync(c => c.Id != id && (c.Name.ToLower() == name.ToLower() || c.ProviderCode == code), ct))
        {
            throw new InvalidOperationException("Aynı ad veya koda sahip başka bir kargo firması mevcut.");
        }

        company.Name = name;
        company.ProviderCode = code;
        company.TrackingUrlTemplate = template;
        company.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return new CargoCompanyDto(company.Id, company.Name, company.ProviderCode, company.TrackingUrlTemplate, company.IsActive, company.Shipments.Count);
    }

    public async Task<CargoCompanyDto> SetCargoCompanyStatusAsync(
        int id,
        bool isActive,
        CancellationToken ct = default)
    {
        CargoCompany company = await db.CargoCompanies
            .Include(c => c.Shipments)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new KeyNotFoundException("Kargo firması bulunamadı.");

        company.IsActive = isActive;
        await db.SaveChangesAsync(ct);

        return new CargoCompanyDto(company.Id, company.Name, company.ProviderCode, company.TrackingUrlTemplate, company.IsActive, company.Shipments.Count);
    }

    public async Task<PagedResult<AdminShipmentListItemDto>> GetAdminShipmentsAsync(
        AdminShipmentQuery query,
        CancellationToken ct = default)
    {
        int pageSize = PagedResult<AdminShipmentListItemDto>.NormalizePageSize(query.PageSize);
        int page = Math.Max(1, query.Page);

        IQueryable<Shipment> q = db.Shipments
            .AsNoTracking()
            .Include(s => s.Order)
                .ThenInclude(o => o.Dealer)
            .Include(s => s.CargoCompany);

        if (query.CargoCompanyId.HasValue)
        {
            int companyId = query.CargoCompanyId.Value;
            q = q.Where(s => s.CargoCompanyId == companyId);
        }

        List<Shipment> rows = await q
            .OrderByDescending(s => s.ShippedAt)
            .ThenByDescending(s => s.UpdatedAt)
            .ToListAsync(ct);

        IEnumerable<Shipment> filtered = rows;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string[] tokens = query.Search.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            filtered = filtered.Where(s => tokens.All(t => MatchesShipmentToken(s, t)));
        }

        List<Shipment> allMatched = filtered.ToList();
        int totalCount = allMatched.Count;
        int totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages)
        {
            page = totalPages;
        }

        List<AdminShipmentListItemDto> items = allMatched
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s =>
            {
                ICargoTrackingProvider provider = providerResolver.Resolve(s.CargoCompany.ProviderCode);
                string trackingUrl = provider.BuildTrackingUrl(s.CargoCompany.TrackingUrlTemplate, s.TrackingNumber);

                return new AdminShipmentListItemDto(
                    s.Id,
                    s.OrderId,
                    s.Order.OrderNumber,
                    s.Order.Dealer.CompanyName,
                    (int)s.Order.Status,
                    OrderStatusHelper.GetLabel(s.Order.Status),
                    s.Order.TotalAmount,
                    s.CargoCompanyId,
                    s.CargoCompany.Name,
                    s.TrackingNumber,
                    trackingUrl,
                    s.ShippedAt,
                    s.Description,
                    s.UpdatedAt);
            })
            .ToList();

        return new PagedResult<AdminShipmentListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<OrderDetailDto> UpsertOrderShipmentAsync(
        Guid orderId,
        Guid adminUserId,
        UpsertShipmentRequest request,
        CancellationToken ct = default)
    {
        Order order = await db.Orders
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new KeyNotFoundException("Kargo bilgisi girilecek sipariş bulunamadı.");

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("İptal edilen siparişe kargo bilgisi girilemez.");
        }

        CargoCompany cargo = await db.CargoCompanies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CargoCompanyId, ct)
            ?? throw new KeyNotFoundException("Seçilen kargo firması bulunamadı.");

        if (!cargo.IsActive)
        {
            throw new InvalidOperationException("Pasif durumdaki kargo firması seçilemez.");
        }

        DateTime now = DateTime.UtcNow;
        DateTime shippedAt = request.ShippedAt?.ToUniversalTime() ?? now;
        string trackingNo = request.TrackingNumber.Trim();
        string? desc = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        if (order.Shipment is null)
        {
            db.Shipments.Add(new Shipment
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                CargoCompanyId = cargo.Id,
                TrackingNumber = trackingNo,
                ShippedAt = shippedAt,
                Description = desc,
                UpdatedAt = now
            });
        }
        else
        {
            order.Shipment.CargoCompanyId = cargo.Id;
            order.Shipment.TrackingNumber = trackingNo;
            order.Shipment.ShippedAt = shippedAt;
            order.Shipment.Description = desc;
            order.Shipment.UpdatedAt = now;
        }

        if (request.MarkOrderAsShipped &&
            order.Status is not OrderStatus.Shipped and not OrderStatus.Completed and not OrderStatus.Cancelled)
        {
            OrderStatus oldStatus = order.Status;
            order.Status = OrderStatus.Shipped;
            order.UpdatedAt = now;

            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                OldStatus = oldStatus,
                NewStatus = OrderStatus.Shipped,
                ChangedByUserId = adminUserId,
                Note = $"{cargo.Name} kargoya verildi (Takip No: {trackingNo})",
                ChangedAt = now
            });
        }
        else
        {
            order.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);

        return await orderService.GetAdminOrderDetailAsync(orderId, ct);
    }

    public async Task<OrderDetailDto> DeleteOrderShipmentAsync(Guid orderId, CancellationToken ct = default)
    {
        Order order = await db.Orders
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new KeyNotFoundException("Sipariş bulunamadı.");

        if (order.Shipment is not null)
        {
            db.Shipments.Remove(order.Shipment);
            order.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        return await orderService.GetAdminOrderDetailAsync(orderId, ct);
    }

    private static void ValidateTrackingTemplate(string template)
    {
        if (!template.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            !template.Contains("{trackingNumber}", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Kargo takip URL şablonu 'https://' ile başlamalı ve '{trackingNumber}' yer tutucusunu içermelidir.");
        }
    }

    private static bool MatchesShipmentToken(Shipment s, string token) =>
        TrCompare.IndexOf(s.Order.OrderNumber, token, CompareOptions.IgnoreCase) >= 0 ||
        TrCompare.IndexOf(s.TrackingNumber, token, CompareOptions.IgnoreCase) >= 0 ||
        TrCompare.IndexOf(s.Order.Dealer.CompanyName, token, CompareOptions.IgnoreCase) >= 0 ||
        TrCompare.IndexOf(s.CargoCompany.Name, token, CompareOptions.IgnoreCase) >= 0;
}
