using B2B.Application.Admin;
using B2B.Application.Interfaces;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class AdminDealerService(
    IB2BDbContext db,
    IPasswordHashService passwordHasher) : IAdminDealerService
{
    public async Task<IReadOnlyList<AdminDealerDto>> GetDealersAsync(
        string? search,
        bool? isActive,
        CancellationToken ct = default)
    {
        var rawDealers = await db.Dealers
            .AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.Id,
                d.UserId,
                d.User.Email,
                d.User.FullName,
                d.CompanyName,
                d.TaxNumber,
                d.TaxOffice,
                d.Phone,
                d.City,
                d.Address,
                d.IsActive,
                d.CreatedAt,
                OrderTotals = d.Orders
                    .Where(o => o.Status != OrderStatus.Cancelled)
                    .Select(o => o.TotalAmount)
                    .ToList()
            })
            .ToListAsync(ct);

        IEnumerable<AdminDealerDto> mapped = rawDealers.Select(d => new AdminDealerDto(
            d.Id,
            d.UserId,
            d.Email,
            d.FullName,
            d.CompanyName,
            d.TaxNumber,
            d.TaxOffice,
            d.Phone,
            d.City,
            d.Address,
            d.IsActive,
            d.OrderTotals.Count,
            d.OrderTotals.Sum(),
            d.CreatedAt));

        if (isActive.HasValue)
        {
            mapped = mapped.Where(d => d.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            mapped = mapped.Where(d =>
                d.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                d.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                d.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(d.City) && d.City.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(d.TaxNumber) && d.TaxNumber.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return mapped.ToList();
    }

    public async Task<AdminDealerDto> CreateDealerAsync(CreateDealerRequest request, CancellationToken ct = default)
    {
        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail, ct))
        {
            throw new InvalidOperationException("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
        }

        Role dealerRole = await db.Roles
            .FirstOrDefaultAsync(r => r.Name == RoleNames.Dealer, ct)
            ?? throw new InvalidOperationException("Bayi rolü sistemde tanımlı değil.");

        DateTime now = DateTime.UtcNow;
        var userId = Guid.NewGuid();
        var dealerId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            RoleId = dealerRole.Id,
            Email = normalizedEmail,
            PasswordHash = passwordHasher.HashPassword(request.Password),
            FullName = request.FullName.Trim(),
            IsActive = true,
            PreferredTheme = ThemeNames.CorporateNavy,
            CreatedAt = now
        };

        var dealer = new Dealer
        {
            Id = dealerId,
            UserId = userId,
            CompanyName = request.CompanyName.Trim(),
            TaxNumber = NormalizeOptional(request.TaxNumber),
            TaxOffice = NormalizeOptional(request.TaxOffice),
            Phone = NormalizeOptional(request.Phone),
            City = NormalizeOptional(request.City),
            Address = NormalizeOptional(request.Address),
            IsActive = true,
            CreatedAt = now
        };

        db.Users.Add(user);
        db.Dealers.Add(dealer);
        await db.SaveChangesAsync(ct);

        return new AdminDealerDto(
            dealer.Id,
            user.Id,
            user.Email,
            user.FullName,
            dealer.CompanyName,
            dealer.TaxNumber,
            dealer.TaxOffice,
            dealer.Phone,
            dealer.City,
            dealer.Address,
            dealer.IsActive,
            0,
            0m,
            dealer.CreatedAt);
    }

    public async Task<AdminDealerDto> UpdateDealerAsync(
        Guid dealerId,
        UpdateDealerRequest request,
        CancellationToken ct = default)
    {
        Dealer? dealer = await db.Dealers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == dealerId, ct);

        if (dealer is null)
        {
            throw new KeyNotFoundException("Güncellenecek bayi bulunamadı.");
        }

        dealer.User.FullName = request.FullName.Trim();
        dealer.CompanyName = request.CompanyName.Trim();
        dealer.TaxNumber = NormalizeOptional(request.TaxNumber);
        dealer.TaxOffice = NormalizeOptional(request.TaxOffice);
        dealer.Phone = NormalizeOptional(request.Phone);
        dealer.City = NormalizeOptional(request.City);
        dealer.Address = NormalizeOptional(request.Address);

        await db.SaveChangesAsync(ct);

        return await BuildDealerDtoAsync(dealer, ct);
    }

    public async Task<AdminDealerDto> SetDealerStatusAsync(
        Guid dealerId,
        bool isActive,
        CancellationToken ct = default)
    {
        Dealer? dealer = await db.Dealers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == dealerId, ct);

        if (dealer is null)
        {
            throw new KeyNotFoundException("Durumu güncellenecek bayi bulunamadı.");
        }

        dealer.IsActive = isActive;
        dealer.User.IsActive = isActive;

        if (!isActive)
        {
            DateTime now = DateTime.UtcNow;
            List<RefreshToken> activeTokens = await db.RefreshTokens
                .Where(r => r.UserId == dealer.UserId && r.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (RefreshToken token in activeTokens)
            {
                token.RevokedAtUtc = now;
            }
        }

        await db.SaveChangesAsync(ct);

        return await BuildDealerDtoAsync(dealer, ct);
    }

    private async Task<AdminDealerDto> BuildDealerDtoAsync(Dealer dealer, CancellationToken ct)
    {
        List<decimal> orderTotals = await db.Orders
            .AsNoTracking()
            .Where(o => o.DealerId == dealer.Id && o.Status != OrderStatus.Cancelled)
            .Select(o => o.TotalAmount)
            .ToListAsync(ct);

        return new AdminDealerDto(
            dealer.Id,
            dealer.UserId,
            dealer.User.Email,
            dealer.User.FullName,
            dealer.CompanyName,
            dealer.TaxNumber,
            dealer.TaxOffice,
            dealer.Phone,
            dealer.City,
            dealer.Address,
            dealer.IsActive,
            orderTotals.Count,
            orderTotals.Sum(),
            dealer.CreatedAt);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
