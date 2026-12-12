using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Admin;

public sealed record AdminDealerDto(
    Guid Id,
    Guid UserId,
    string Email,
    string FullName,
    string CompanyName,
    string? TaxNumber,
    string? TaxOffice,
    string? Phone,
    string? City,
    string? Address,
    bool IsActive,
    int OrderCount,
    decimal TotalOrderAmount,
    DateTime CreatedAt);

public sealed class CreateDealerRequest
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [MaxLength(180, ErrorMessage = "E-posta en fazla 180 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(8, ErrorMessage = "Bayi şifresi en az 8 karakter olmalıdır.")]
    [MaxLength(128, ErrorMessage = "Şifre en fazla 128 karakter olabilir.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yetkili ad soyad zorunludur.")]
    [MaxLength(120, ErrorMessage = "Yetkili adı en fazla 120 karakter olabilir.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Firma unvanı zorunludur.")]
    [MaxLength(200, ErrorMessage = "Firma unvanı en fazla 200 karakter olabilir.")]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Vergi numarası en fazla 20 karakter olabilir.")]
    public string? TaxNumber { get; set; }

    [MaxLength(100, ErrorMessage = "Vergi dairesi en fazla 100 karakter olabilir.")]
    public string? TaxOffice { get; set; }

    [MaxLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    public string? Phone { get; set; }

    [MaxLength(80, ErrorMessage = "Şehir en fazla 80 karakter olabilir.")]
    public string? City { get; set; }

    [MaxLength(400, ErrorMessage = "Adres en fazla 400 karakter olabilir.")]
    public string? Address { get; set; }
}

public sealed class UpdateDealerRequest
{
    [Required(ErrorMessage = "Yetkili ad soyad zorunludur.")]
    [MaxLength(120, ErrorMessage = "Yetkili adı en fazla 120 karakter olabilir.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Firma unvanı zorunludur.")]
    [MaxLength(200, ErrorMessage = "Firma unvanı en fazla 200 karakter olabilir.")]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Vergi numarası en fazla 20 karakter olabilir.")]
    public string? TaxNumber { get; set; }

    [MaxLength(100, ErrorMessage = "Vergi dairesi en fazla 100 karakter olabilir.")]
    public string? TaxOffice { get; set; }

    [MaxLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    public string? Phone { get; set; }

    [MaxLength(80, ErrorMessage = "Şehir en fazla 80 karakter olabilir.")]
    public string? City { get; set; }

    [MaxLength(400, ErrorMessage = "Adres en fazla 400 karakter olabilir.")]
    public string? Address { get; set; }
}

public sealed record UpdateDealerStatusRequest(bool IsActive);
