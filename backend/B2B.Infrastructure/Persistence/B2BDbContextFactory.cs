using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace B2B.Infrastructure.Persistence;

/// <summary>
/// Migration ve SQL script üretimi için tasarım zamanı (Design-Time) fabrika sınıfı.
/// SUPABASE_DB_CONNECTION_STRING / DATABASE_URL varsa PostgreSQL (Npgsql), yoksa Azure SQL / LocalDB kullanır.
/// </summary>
public sealed class B2BDbContextFactory : IDesignTimeDbContextFactory<B2BDbContext>
{
    public B2BDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<B2BDbContext>();

        string? pgConn = Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(pgConn))
        {
            string? databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
            if (DatabaseConfigurationHelper.IsPostgresConnectionString(databaseUrl))
            {
                pgConn = databaseUrl;
            }
        }

        if (!string.IsNullOrWhiteSpace(pgConn))
        {
            optionsBuilder.UseNpgsql(
                DatabaseConfigurationHelper.NormalizePostgresConnectionString(pgConn),
                npgsql =>
                {
                    npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(15), null);
                });

            return new B2BDbContext(optionsBuilder.Options);
        }

        string? sqlConn = Environment.GetEnvironmentVariable("AZURE_SQL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(sqlConn))
        {
            sqlConn = "Server=(localdb)\\mssqllocaldb;Database=B2BTelefonDesignTime;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        optionsBuilder.UseSqlServer(sqlConn, sql =>
        {
            sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(15), null);
        });

        return new B2BDbContext(optionsBuilder.Options);
    }
}
