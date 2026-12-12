namespace B2B.Domain.Entities;

public class PhoneBrand
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProductPhoneBrand> ProductPhoneBrands { get; set; } = new List<ProductPhoneBrand>();
}
