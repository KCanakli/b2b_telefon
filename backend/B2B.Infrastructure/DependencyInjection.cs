using System.Text;
using B2B.Application.Interfaces;
using B2B.Infrastructure.Cargo;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using B2B.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace B2B.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string? webRootPath = null)
    {
        ResolvedDatabaseConfig dbConfig = DatabaseConfigurationHelper.Resolve(configuration);

        if (dbConfig.Provider == DatabaseProviderKind.PostgreSql)
        {
            services.AddDbContext<B2BDbContext>(options =>
                options.UseNpgsql(dbConfig.ConnectionString, npgsql =>
                {
                    npgsql.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(15),
                        errorCodesToAdd: null);
                    npgsql.CommandTimeout(30);
                }));
        }
        else if (dbConfig.Provider == DatabaseProviderKind.SqlServer)
        {
            services.AddDbContext<B2BDbContext>(options =>
                options.UseSqlServer(dbConfig.ConnectionString, sql =>
                {
                    sql.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(15),
                        errorNumbersToAdd: null);
                    sql.CommandTimeout(30);
                }));
        }
        else
        {
            // Bağlantı dizesi henüz girilmediyse API sağlık kontrolünün açılabilmesi için geçici yedek kayıt
            services.AddDbContext<B2BDbContext>(options =>
                options.UseNpgsql("Host=127.0.0.1;Port=5432;Database=b2b_pending_config;Username=postgres;Password=pending;"));
        }

        string secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
            ?? configuration["Jwt:SecretKey"]
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(secretKey) || Encoding.UTF8.GetByteCount(secretKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT_SECRET_KEY yapılandırması eksik veya 32 bayttan kısa. Lütfen .env dosyasına en az 32 karakterli güvenli bir JWT_SECRET_KEY tanımlayın.");
        }

        string issuer = Environment.GetEnvironmentVariable("JWT_ISSUER")
            ?? configuration["Jwt:Issuer"]
            ?? "B2B.Telefon.API";

        string audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")
            ?? configuration["Jwt:Audience"]
            ?? "B2B.Telefon.Web";

        services.Configure<JwtOptions>(opts =>
        {
            opts.SecretKey = secretKey;
            opts.Issuer = issuer;
            opts.Audience = audience;
            opts.AccessTokenMinutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out int accessMin) ? accessMin : 15;
            opts.RefreshTokenDays = int.TryParse(configuration["Jwt:RefreshTokenDays"], out int refreshDays) ? refreshDays : 7;
        });

        services.Configure<ImageStorageOptions>(opts =>
        {
            opts.WebRootPath = string.IsNullOrWhiteSpace(webRootPath)
                ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
                : webRootPath;
        });

        services.AddScoped<IB2BDbContext>(sp => sp.GetRequiredService<B2BDbContext>());
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IImageStorageService, LocalImageStorageService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAdminDealerService, AdminDealerService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();
        services.AddScoped<ICatalogBrowseService, CatalogBrowseService>();
        services.AddScoped<IDealerDashboardService, DealerDashboardService>();
        services.AddScoped<IDealerCartService, DealerCartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IShipmentService, ShipmentService>();
        services.AddSingleton<ICargoTrackingProvider, TemplateCargoTrackingProvider>();
        services.AddSingleton<ICargoTrackingProviderResolver, CargoTrackingProviderResolver>();

        return services;
    }
}
