namespace B2B.Domain.Entities;

public class ProductPhoneBrand
{
    public Guid ProductId { get; set; }
    public int PhoneBrandId { get; set; }

    public Product Product { get; set; } = null!;
    public PhoneBrand PhoneBrand { get; set; } = null!;
}
