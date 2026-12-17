using Microsoft.Extensions.Configuration;
using Npgsql;

namespace B2B.Infrastructure.Persistence;

public enum DatabaseProviderKind
{
    None,
    PostgreSql,
    SqlServer
}

public sealed record ResolvedDatabaseConfig(
    DatabaseProviderKind Provider,
    string ConnectionString,
    string ProviderDisplayName);

/// <summary>
/// Ortam değişkenleri ve yapılandırma üzerinden veritabanı sağlayıcısını (Supabase PostgreSQL / Azure SQL)
/// çözümler ve Supabase URI bağlantı dizelerini Npgsql ile uyumlu hale getirir.
/// </summary>
public static class DatabaseConfigurationHelper
{
    public static ResolvedDatabaseConfig Resolve(IConfiguration configuration)
    {
        string? supabaseConn = Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(supabaseConn))
        {
            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.PostgreSql,
                NormalizePostgresConnectionString(supabaseConn),
                "SupabasePostgreSQL");
        }

        string? databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrWhiteSpace(databaseUrl) && IsPostgresConnectionString(databaseUrl))
        {
            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.PostgreSql,
                NormalizePostgresConnectionString(databaseUrl),
                "SupabasePostgreSQL");
        }

        string? azureSqlConn = Environment.GetEnvironmentVariable("AZURE_SQL_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(azureSqlConn))
        {
            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.SqlServer,
                azureSqlConn.Trim(),
                "AzureSqlServer");
        }

        string? defaultConn = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(defaultConn))
        {
            if (IsPostgresConnectionString(defaultConn))
            {
                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.PostgreSql,
                    NormalizePostgresConnectionString(defaultConn),
                    "SupabasePostgreSQL");
            }

            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.SqlServer,
                defaultConn.Trim(),
                "AzureSqlServer");
        }

        return new ResolvedDatabaseConfig(
            DatabaseProviderKind.None,
            string.Empty,
            "Unconfigured");
    }

    public static bool IsPostgresConnectionString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();
        return trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizePostgresConnectionString(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new ArgumentException("PostgreSQL bağlantı dizesi boş olamaz.", nameof(raw));
        }

        string trimmed = raw.Trim();

        if (trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            Uri uri;
            try
            {
                uri = new Uri(trimmed);
            }
            catch (UriFormatException)
            {
                throw new FormatException(
                    "PostgreSQL bağlantı URI biçimi geçersiz. Lütfen Supabase Session Pooler URI'sini kontrol edin.");
            }

            string pathDb = uri.AbsolutePath.Trim('/');
            string database = string.IsNullOrWhiteSpace(pathDb)
                ? "postgres"
                : Uri.UnescapeDataString(pathDb);

            string username = string.Empty;
            string password = string.Empty;
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                int colonIdx = uri.UserInfo.IndexOf(':');
                if (colonIdx >= 0)
                {
                    username = Uri.UnescapeDataString(uri.UserInfo[..colonIdx]);
                    password = Uri.UnescapeDataString(uri.UserInfo[(colonIdx + 1)..]);
                }
                else
                {
                    username = Uri.UnescapeDataString(uri.UserInfo);
                }
            }

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = database,
                Username = username,
                Password = password,
                SslMode = SslMode.Require,
                Pooling = true,
                CommandTimeout = 30,
                Timeout = 15
            };

            ApplyQueryParameters(uri.Query, builder);

            if (builder.Port == 6543)
            {
                builder.MaxAutoPrepare = 0;
            }

            return builder.ConnectionString;
        }

        NpgsqlConnectionStringBuilder kvBuilder;
        try
        {
            kvBuilder = new NpgsqlConnectionStringBuilder(trimmed);
        }
        catch (ArgumentException)
        {
            throw new FormatException(
                "PostgreSQL anahtar-değer bağlantı dizesi çözümlenemedi.");
        }

        if (!string.IsNullOrWhiteSpace(kvBuilder.Host) &&
            kvBuilder.Host.Contains("supabase", StringComparison.OrdinalIgnoreCase) &&
            kvBuilder.SslMode < SslMode.Require)
        {
            kvBuilder.SslMode = SslMode.Require;
        }

        if (kvBuilder.Port == 6543)
        {
            kvBuilder.MaxAutoPrepare = 0;
        }

        if (kvBuilder.CommandTimeout == 0)
        {
            kvBuilder.CommandTimeout = 30;
        }

        return kvBuilder.ConnectionString;
    }

    private static void ApplyQueryParameters(string query, NpgsqlConnectionStringBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        string clean = query.TrimStart('?');
        foreach (string part in clean.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eqIdx = part.IndexOf('=');
            if (eqIdx <= 0)
            {
                continue;
            }

            string key = Uri.UnescapeDataString(part[..eqIdx]).Trim();
            string val = Uri.UnescapeDataString(part[(eqIdx + 1)..]).Trim();

            if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            {
                string normalizedEnum = val.Replace("-", string.Empty, StringComparison.Ordinal);
                if (Enum.TryParse<SslMode>(normalizedEnum, ignoreCase: true, out SslMode mode))
                {
                    builder.SslMode = mode;
                }
            }
            else if (key.Equals("pooling", StringComparison.OrdinalIgnoreCase) &&
                     bool.TryParse(val, out bool pooling))
            {
                builder.Pooling = pooling;
            }
            else if (key.Equals("commandtimeout", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(val, out int cmdTimeout) && cmdTimeout > 0)
            {
                builder.CommandTimeout = cmdTimeout;
            }
        }
    }
}
