using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Carts;

public sealed record CartItemDto(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string? PrimaryImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    bool IsProductActive);

public sealed record CartDto(
    Guid? CartId,
    IReadOnlyList<CartItemDto> Items,
    int TotalItemCount,
    int DistinctProductCount,
    decimal TotalAmount,
    bool HasUnavailableItems,
    DateTime UpdatedAt);

public sealed class AddCartItemRequest
{
    [Required(ErrorMessage = "Ürün seçimi zorunludur.")]
    public Guid ProductId { get; set; }

    [Range(1, 9999, ErrorMessage = "Miktar 1 ile 9999 arasında olmalıdır.")]
    public int Quantity { get; set; } = 1;
}

public sealed class UpdateCartItemRequest
{
    [Range(0, 9999, ErrorMessage = "Miktar 0 ile 9999 arasında olmalıdır.")]
    public int Quantity { get; set; }
}
