using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace B2B.Infrastructure.Persistence;

/// <summary>
/// Migration ve SQL script üretimi için tasarım zamanı (Design-Time) fabrika sınıfı.
/// Ortamda AZURE_SQL_CONNECTION_STRING yoksa yalnızca şema üretimi için yer tutucu kullanır.
/// </summary>
public sealed class B2BDbContextFactory : IDesignTimeDbContextFactory<B2BDbContext>
{
    public B2BDbContext CreateDbContext(string[] args)
    {
        string? connStr = Environment.GetEnvironmentVariable("AZURE_SQL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            connStr = "Server=(localdb)\\mssqllocaldb;Database=B2BTelefonDesignTime;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        var optionsBuilder = new DbContextOptionsBuilder<B2BDbContext>();
        optionsBuilder.UseSqlServer(connStr, sql =>
        {
            sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(15), null);
        });

        return new B2BDbContext(optionsBuilder.Options);
    }
}
