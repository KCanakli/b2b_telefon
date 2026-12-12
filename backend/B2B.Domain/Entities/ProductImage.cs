namespace B2B.Domain.Entities;

public class ProductImage
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public bool IsPrimary { get; set; } = true;
    public int SortOrder { get; set; } = 1;

    public Product Product { get; set; } = null!;
}
