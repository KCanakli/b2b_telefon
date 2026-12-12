using System.Globalization;
using System.Security.Cryptography;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Application.Orders;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class OrderService(
    IB2BDbContext db,
    ICargoTrackingProvider cargoTrackingProvider) : IOrderService
{
    private static readonly CompareInfo TrCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public async Task<OrderDetailDto> CreateOrderFromCartAsync(
        Guid dealerId,
        Guid userId,
        CreateOrderRequest request,
        CancellationToken ct = default)
    {
        bool dealerActive = await db.Dealers
            .AsNoTracking()
            .AnyAsync(d => d.Id == dealerId && d.UserId == userId && d.IsActive && d.User.IsActive, ct);

        if (!dealerActive)
        {
            throw new UnauthorizedAccessException("Aktif bayi hesabınız doğrulanamadı.");
        }

        Cart? cart = await db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.DealerId == dealerId, ct);

        if (cart is null || cart.Items.Count == 0)
        {
            throw new InvalidOperationException("Sepetiniz boş olduğu için sipariş oluşturulamaz.");
        }

        foreach (CartItem item in cart.Items)
        {
            if (item.Quantity < 1)
            {
                throw new InvalidOperationException("Sepette geçersiz miktara sahip ürün bulunuyor.");
            }

            if (!item.Product.IsActive)
            {
                throw new InvalidOperationException(
                    $"'{item.Product.Name}' ürünü satışa kapalıdır. Sipariş oluşturmadan önce lütfen sepetten çıkarın.");
            }
        }

        DateTime now = DateTime.UtcNow;
        string orderNumber = await GenerateUniqueOrderNumberAsync(now, ct);
        Guid orderId = Guid.NewGuid();

        var order = new Order
        {
            Id = orderId,
            OrderNumber = orderNumber,
            DealerId = dealerId,
            Status = OrderStatus.New,
            DealerNote = string.IsNullOrWhiteSpace(request.DealerNote) ? null : request.DealerNote.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        decimal totalAmount = 0m;
        foreach (CartItem cartItem in cart.Items.OrderBy(i => i.Product.Code))
        {
            decimal lineTotal = decimal.Round(cartItem.Product.Price * cartItem.Quantity, 2, MidpointRounding.AwayFromZero);
            totalAmount += lineTotal;

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                ProductId = cartItem.ProductId,
                ProductCodeSnapshot = cartItem.Product.Code,
                ProductNameSnapshot = cartItem.Product.Name,
                UnitPriceSnapshot = cartItem.Product.Price,
                Quantity = cartItem.Quantity,
                LineTotal = lineTotal
            });
        }

        order.TotalAmount = totalAmount;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            OldStatus = null,
            NewStatus = OrderStatus.New,
            ChangedByUserId = userId,
            Note = "Sipariş bayi tarafından oluşturuldu.",
            ChangedAt = now
        });

        db.Orders.Add(order);

        foreach (CartItem cartItem in cart.Items.ToList())
        {
            db.CartItems.Remove(cartItem);
        }
        cart.UpdatedAt = now;

        await db.SaveChangesAsync(ct);

        Order loaded = (await LoadOrderDetailQuery().FirstOrDefaultAsync(o => o.Id == orderId, ct))!;
        return MapOrderDetail(loaded);
    }

    public async Task<PagedResult<OrderListItemDto>> GetDealerOrdersAsync(
        Guid dealerId,
        DealerOrderQuery query,
        CancellationToken ct = default)
    {
        IQueryable<Order> q = BuildListBaseQuery().Where(o => o.DealerId == dealerId);

        switch (query.Group?.Trim().ToLowerInvariant())
        {
            case "new":
                q = q.Where(o =>
                    o.Status == OrderStatus.New ||
                    o.Status == OrderStatus.PendingApproval ||
                    o.Status == OrderStatus.Approved);
                break;
            case "preparing":
                q = q.Where(o => o.Status == OrderStatus.Preparing);
                break;
            case "shipped":
                q = q.Where(o => o.Status == OrderStatus.Shipped);
                break;
            case "completed":
                q = q.Where(o => o.Status == OrderStatus.Completed);
                break;
            case "cancelled":
                q = q.Where(o => o.Status == OrderStatus.Cancelled);
                break;
        }

        if (query.OnlyOpen == true)
        {
            q = q.Where(o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled);
        }

        return await ExecutePagedListAsync(q, query.Search, query.Page, query.PageSize, includeCompanyInSearch: false, ct);
    }

    public async Task<OrderDetailDto> GetDealerOrderDetailAsync(
        Guid dealerId,
        Guid orderId,
        CancellationToken ct = default)
    {
        Order? order = await LoadOrderDetailQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.DealerId == dealerId, ct);

        if (order is null)
        {
            throw new KeyNotFoundException("Sipariş bulunamadı.");
        }

        return MapOrderDetail(order);
    }

    public async Task<PagedResult<OrderListItemDto>> GetAdminOrdersAsync(
        AdminOrderQuery query,
        CancellationToken ct = default)
    {
        IQueryable<Order> q = BuildListBaseQuery();

        if (query.Status.HasValue && Enum.IsDefined(typeof(OrderStatus), query.Status.Value))
        {
            OrderStatus status = (OrderStatus)query.Status.Value;
            q = q.Where(o => o.Status == status);
        }

        if (query.DealerId.HasValue)
        {
            Guid dealerId = query.DealerId.Value;
            q = q.Where(o => o.DealerId == dealerId);
        }

        if (query.OnlyOpen == true)
        {
            q = q.Where(o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled);
        }

        return await ExecutePagedListAsync(q, query.Search, query.Page, query.PageSize, includeCompanyInSearch: true, ct);
    }

    public async Task<OrderDetailDto> GetAdminOrderDetailAsync(Guid orderId, CancellationToken ct = default)
    {
        Order? order = await LoadOrderDetailQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null)
        {
            throw new KeyNotFoundException("Sipariş bulunamadı.");
        }

        return MapOrderDetail(order);
    }

    public async Task<OrderDetailDto> UpdateOrderStatusAsync(
        Guid orderId,
        Guid adminUserId,
        UpdateOrderStatusRequest request,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(typeof(OrderStatus), request.NewStatus))
        {
            throw new InvalidOperationException("Geçersiz sipariş durumu seçildi.");
        }

        Order? order = await db.Orders
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null)
        {
            throw new KeyNotFoundException("Durumu güncellenecek sipariş bulunamadı.");
        }

        var newStatus = (OrderStatus)request.NewStatus;
        if (order.Status == newStatus)
        {
            throw new InvalidOperationException("Sipariş zaten seçilen durumdadır.");
        }

        DateTime now = DateTime.UtcNow;
        OrderStatus oldStatus = order.Status;
        order.Status = newStatus;
        order.UpdatedAt = now;

        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByUserId = adminUserId,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ChangedAt = now
        });

        await db.SaveChangesAsync(ct);

        Order loaded = (await LoadOrderDetailQuery().FirstOrDefaultAsync(o => o.Id == orderId, ct))!;
        return MapOrderDetail(loaded);
    }

    private IQueryable<Order> BuildListBaseQuery() =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Dealer)
            .Include(o => o.Items)
            .Include(o => o.Shipment)
                .ThenInclude(s => s!.CargoCompany);

    private IQueryable<Order> LoadOrderDetailQuery() =>
        db.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(o => o.Dealer)
                .ThenInclude(d => d.User)
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
                .ThenInclude(h => h.ChangedByUser)
            .Include(o => o.Shipment)
                .ThenInclude(s => s!.CargoCompany);

    private async Task<PagedResult<OrderListItemDto>> ExecutePagedListAsync(
        IQueryable<Order> query,
        string? search,
        int requestedPage,
        int requestedPageSize,
        bool includeCompanyInSearch,
        CancellationToken ct)
    {
        int pageSize = PagedResult<OrderListItemDto>.NormalizePageSize(requestedPageSize);
        int page = Math.Max(1, requestedPage);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string[] tokens = search.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            List<Order> candidates = await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync(ct);

            List<Order> matched = candidates
                .Where(o => tokens.All(t => MatchesOrderSearchToken(o, t, includeCompanyInSearch)))
                .ToList();

            int filteredTotal = matched.Count;
            int filteredTotalPages = filteredTotal == 0 ? 1 : (int)Math.Ceiling(filteredTotal / (double)pageSize);
            if (page > filteredTotalPages)
            {
                page = filteredTotalPages;
            }

            List<OrderListItemDto> pagedDtos = matched
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapOrderListItem)
                .ToList();

            return new PagedResult<OrderListItemDto>
            {
                Items = pagedDtos,
                TotalCount = filteredTotal,
                Page = page,
                PageSize = pageSize
            };
        }

        int totalCount = await query.CountAsync(ct);
        int totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages)
        {
            page = totalPages;
        }

        List<Order> rows = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<OrderListItemDto>
        {
            Items = rows.Select(MapOrderListItem).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private static bool MatchesOrderSearchToken(Order order, string token, bool includeCompany)
    {
        if (TrCompare.IndexOf(order.OrderNumber, token, CompareOptions.IgnoreCase) >= 0)
            return true;

        if (includeCompany && TrCompare.IndexOf(order.Dealer.CompanyName, token, CompareOptions.IgnoreCase) >= 0)
            return true;

        if (order.Shipment is not null &&
            TrCompare.IndexOf(order.Shipment.TrackingNumber, token, CompareOptions.IgnoreCase) >= 0)
            return true;

        return order.Items.Any(i =>
            TrCompare.IndexOf(i.ProductCodeSnapshot, token, CompareOptions.IgnoreCase) >= 0 ||
            TrCompare.IndexOf(i.ProductNameSnapshot, token, CompareOptions.IgnoreCase) >= 0);
    }

    private OrderListItemDto MapOrderListItem(Order order)
    {
        string? trackingUrl = order.Shipment is not null
            ? cargoTrackingProvider.BuildTrackingUrl(order.Shipment.CargoCompany.TrackingUrlTemplate, order.Shipment.TrackingNumber)
            : null;

        bool isOpen = order.Status != OrderStatus.Completed && order.Status != OrderStatus.Cancelled;

        return new OrderListItemDto(
            order.Id,
            order.OrderNumber,
            order.DealerId,
            order.Dealer.CompanyName,
            (int)order.Status,
            OrderStatusHelper.GetLabel(order.Status),
            isOpen,
            order.Items.Count,
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt,
            order.Shipment?.CargoCompany.Name,
            order.Shipment?.TrackingNumber,
            trackingUrl);
    }

    private OrderDetailDto MapOrderDetail(Order order)
    {
        bool isOpen = order.Status != OrderStatus.Completed && order.Status != OrderStatus.Cancelled;

        List<OrderItemDto> items = order.Items
            .OrderBy(i => i.ProductCodeSnapshot)
            .Select(i => new OrderItemDto(
                i.Id,
                i.ProductId,
                i.ProductCodeSnapshot,
                i.ProductNameSnapshot,
                i.UnitPriceSnapshot,
                i.Quantity,
                i.LineTotal))
            .ToList();

        List<OrderStatusHistoryDto> history = order.StatusHistory
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new OrderStatusHistoryDto(
                h.Id,
                h.OldStatus.HasValue ? (int)h.OldStatus.Value : null,
                h.OldStatus.HasValue ? OrderStatusHelper.GetLabel(h.OldStatus.Value) : null,
                (int)h.NewStatus,
                OrderStatusHelper.GetLabel(h.NewStatus),
                h.ChangedByUser.FullName,
                h.Note,
                h.ChangedAt))
            .ToList();

        OrderShipmentDto? shipment = order.Shipment is null
            ? null
            : new OrderShipmentDto(
                order.Shipment.CargoCompanyId,
                order.Shipment.CargoCompany.Name,
                order.Shipment.TrackingNumber,
                cargoTrackingProvider.BuildTrackingUrl(
                    order.Shipment.CargoCompany.TrackingUrlTemplate,
                    order.Shipment.TrackingNumber),
                order.Shipment.ShippedAt,
                order.Shipment.Description);

        return new OrderDetailDto(
            order.Id,
            order.OrderNumber,
            order.DealerId,
            order.Dealer.CompanyName,
            order.Dealer.User.FullName,
            order.Dealer.User.Email,
            order.Dealer.Phone,
            order.Dealer.City,
            (int)order.Status,
            OrderStatusHelper.GetLabel(order.Status),
            isOpen,
            order.TotalAmount,
            order.DealerNote,
            order.CreatedAt,
            order.UpdatedAt,
            items,
            history,
            shipment);
    }

    private async Task<string> GenerateUniqueOrderNumberAsync(DateTime nowUtc, CancellationToken ct)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            string suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
            string candidate = $"ORD-{nowUtc:yyyyMMdd}-{suffix}";
            if (!await db.Orders.AnyAsync(o => o.OrderNumber == candidate, ct))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Benzersiz sipariş numarası üretilemedi. Lütfen tekrar deneyin.");
    }
}
