using B2B.Application.Interfaces;
using B2B.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Persistence;

public class B2BDbContext(DbContextOptions<B2BDbContext> options) : DbContext(options), IB2BDbContext
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Dealer> Dealers => Set<Dealer>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<PhoneBrand> PhoneBrands => Set<PhoneBrand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductPhoneBrand> ProductPhoneBrands => Set<ProductPhoneBrand>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<CargoCompany> CargoCompanies => Set<CargoCompany>();
    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(B2BDbContext).Assembly);
    }
}
