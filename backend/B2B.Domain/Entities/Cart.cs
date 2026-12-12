namespace B2B.Domain.Entities;

public class Cart
{
    public Guid Id { get; set; }
    public Guid DealerId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Dealer Dealer { get; set; } = null!;
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
