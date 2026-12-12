using B2B.Application.Carts;

namespace B2B.Application.Interfaces;

public interface IDealerCartService
{
    Task<CartDto> GetCartAsync(Guid dealerId, CancellationToken ct = default);
    Task<CartDto> AddItemAsync(Guid dealerId, AddCartItemRequest request, CancellationToken ct = default);
    Task<CartDto> UpdateItemQuantityAsync(Guid dealerId, Guid productId, int quantity, CancellationToken ct = default);
    Task<CartDto> RemoveItemAsync(Guid dealerId, Guid productId, CancellationToken ct = default);
    Task<CartDto> ClearCartAsync(Guid dealerId, CancellationToken ct = default);
}
