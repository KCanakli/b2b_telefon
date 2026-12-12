using B2B.Application.Carts;
using B2B.Application.Interfaces;
using B2B.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class DealerCartService(IB2BDbContext db) : IDealerCartService
{
    private const int MaxQuantityPerItem = 9999;

    public async Task<CartDto> GetCartAsync(Guid dealerId, CancellationToken ct = default)
    {
        await EnsureActiveDealerAsync(dealerId, ct);

        Cart? cart = await LoadCartWithItemsAsync(dealerId, asNoTracking: true, ct);
        return cart is null ? EmptyCart() : MapCartDto(cart);
    }

    public async Task<CartDto> AddItemAsync(
        Guid dealerId,
        AddCartItemRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveDealerAsync(dealerId, ct);

        if (request.Quantity < 1 || request.Quantity > MaxQuantityPerItem)
        {
            throw new InvalidOperationException($"Miktar 1 ile {MaxQuantityPerItem} arasında olmalıdır.");
        }

        Product? product = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, ct);

        if (product is null)
        {
            throw new KeyNotFoundException("Sepete eklenecek ürün bulunamadı.");
        }

        if (!product.IsActive)
        {
            throw new InvalidOperationException("Pasif durumdaki ürün sepete eklenemez.");
        }

        DateTime now = DateTime.UtcNow;
        Cart? cart = await LoadCartWithItemsAsync(dealerId, asNoTracking: false, ct);
        if (cart is null)
        {
            cart = new Cart
            {
                Id = Guid.NewGuid(),
                DealerId = dealerId,
                UpdatedAt = now
            };
            db.Carts.Add(cart);
        }

        CartItem? existingItem = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);
        if (existingItem is not null)
        {
            long newQty = (long)existingItem.Quantity + request.Quantity;
            if (newQty > MaxQuantityPerItem)
            {
                throw new InvalidOperationException($"Tek kalemde en fazla {MaxQuantityPerItem} adet sipariş verilebilir.");
            }
            existingItem.Quantity = (int)newQty;
        }
        else
        {
            db.CartItems.Add(new CartItem
            {
                Id = Guid.NewGuid(),
                CartId = cart.Id,
                ProductId = product.Id,
                Quantity = request.Quantity
            });
        }

        cart.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        Cart refreshed = (await LoadCartWithItemsAsync(dealerId, asNoTracking: true, ct))!;
        return MapCartDto(refreshed);
    }

    public async Task<CartDto> UpdateItemQuantityAsync(
        Guid dealerId,
        Guid productId,
        int quantity,
        CancellationToken ct = default)
    {
        await EnsureActiveDealerAsync(dealerId, ct);

        if (quantity < 0 || quantity > MaxQuantityPerItem)
        {
            throw new InvalidOperationException($"Miktar 0 ile {MaxQuantityPerItem} arasında olmalıdır.");
        }

        Cart? cart = await LoadCartWithItemsAsync(dealerId, asNoTracking: false, ct);
        CartItem? item = cart?.Items.FirstOrDefault(i => i.ProductId == productId);
        if (cart is null || item is null)
        {
            throw new KeyNotFoundException("Ürün sepetinizde bulunamadı.");
        }

        if (quantity == 0)
        {
            db.CartItems.Remove(item);
        }
        else
        {
            if (!item.Product.IsActive)
            {
                throw new InvalidOperationException("Bu ürün şu anda pasif olduğu için miktar artırılamaz. Ürünü sepetten çıkarabilirsiniz.");
            }
            item.Quantity = quantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        Cart? refreshed = await LoadCartWithItemsAsync(dealerId, asNoTracking: true, ct);
        return refreshed is null ? EmptyCart() : MapCartDto(refreshed);
    }

    public async Task<CartDto> RemoveItemAsync(Guid dealerId, Guid productId, CancellationToken ct = default)
    {
        await EnsureActiveDealerAsync(dealerId, ct);

        Cart? cart = await LoadCartWithItemsAsync(dealerId, asNoTracking: false, ct);
        CartItem? item = cart?.Items.FirstOrDefault(i => i.ProductId == productId);
        if (cart is not null && item is not null)
        {
            db.CartItems.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        Cart? refreshed = await LoadCartWithItemsAsync(dealerId, asNoTracking: true, ct);
        return refreshed is null ? EmptyCart() : MapCartDto(refreshed);
    }

    public async Task<CartDto> ClearCartAsync(Guid dealerId, CancellationToken ct = default)
    {
        await EnsureActiveDealerAsync(dealerId, ct);

        Cart? cart = await LoadCartWithItemsAsync(dealerId, asNoTracking: false, ct);
        if (cart is not null && cart.Items.Count > 0)
        {
            foreach (CartItem item in cart.Items.ToList())
            {
                db.CartItems.Remove(item);
            }
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        return EmptyCart();
    }

    private async Task EnsureActiveDealerAsync(Guid dealerId, CancellationToken ct)
    {
        bool existsAndActive = await db.Dealers
            .AsNoTracking()
            .AnyAsync(d => d.Id == dealerId && d.IsActive, ct);

        if (!existsAndActive)
        {
            throw new UnauthorizedAccessException("Aktif bayi hesabınız bulunamadı.");
        }
    }

    private Task<Cart?> LoadCartWithItemsAsync(Guid dealerId, bool asNoTracking, CancellationToken ct)
    {
        IQueryable<Cart> q = db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Images);

        if (asNoTracking)
        {
            q = q.AsNoTracking();
        }

        return q.FirstOrDefaultAsync(c => c.DealerId == dealerId, ct);
    }

    private static CartDto MapCartDto(Cart cart)
    {
        List<CartItemDto> items = cart.Items
            .OrderBy(i => i.Product.Code)
            .Select(i =>
            {
                string? primaryImageUrl = i.Product.Images
                    .OrderByDescending(img => img.IsPrimary)
                    .ThenBy(img => img.SortOrder)
                    .Select(img => img.FilePath)
                    .FirstOrDefault();

                decimal lineTotal = decimal.Round(i.Product.Price * i.Quantity, 2, MidpointRounding.AwayFromZero);

                return new CartItemDto(
                    i.ProductId,
                    i.Product.Code,
                    i.Product.Name,
                    primaryImageUrl,
                    i.Product.Price,
                    i.Quantity,
                    lineTotal,
                    i.Product.IsActive);
            })
            .ToList();

        int totalItemCount = items.Sum(i => i.Quantity);
        decimal totalAmount = items.Sum(i => i.LineTotal);
        bool hasUnavailableItems = items.Any(i => !i.IsProductActive);

        return new CartDto(
            cart.Id,
            items,
            totalItemCount,
            items.Count,
            totalAmount,
            hasUnavailableItems,
            cart.UpdatedAt);
    }

    private static CartDto EmptyCart() =>
        new(null, Array.Empty<CartItemDto>(), 0, 0, 0m, false, DateTime.UtcNow);
}
