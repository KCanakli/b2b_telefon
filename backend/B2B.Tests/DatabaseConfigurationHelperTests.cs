using B2B.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Npgsql;

namespace B2B.Tests;

public class DatabaseConfigurationHelperTests
{
    [Fact]
    public void NormalizePostgresConnectionString_SessionPoolerUri_DecodesCredentialsAndEnforcesSsl()
    {
        const string uri =
            "postgresql://postgres.demo123:P%40ss%23Word@aws-0-eu-central-1.pooler.supabase.com:5432/postgres";

        string normalized = DatabaseConfigurationHelper.NormalizePostgresConnectionString(uri);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("aws-0-eu-central-1.pooler.supabase.com", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("postgres", builder.Database);
        Assert.Equal("postgres.demo123", builder.Username);
        Assert.Equal("P@ss#Word", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
        Assert.True(builder.Pooling);
    }

    [Fact]
    public void NormalizePostgresConnectionString_TransactionPoolerPort6543_DisablesAutoPrepare()
    {
        const string uri =
            "postgres://postgres.demo123:Secret123@aws-0-eu-central-1.pooler.supabase.com:6543/postgres?sslmode=require";

        string normalized = DatabaseConfigurationHelper.NormalizePostgresConnectionString(uri);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal(6543, builder.Port);
        Assert.Equal(0, builder.MaxAutoPrepare);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void NormalizePostgresConnectionString_KeyValueSupabaseHost_UpgradesSslModeToRequire()
    {
        const string kv =
            "Host=aws-0-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.abc;Password=testpass;SSL Mode=Disable";

        string normalized = DatabaseConfigurationHelper.NormalizePostgresConnectionString(kv);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal(SslMode.Require, builder.SslMode);
        Assert.Equal(30, builder.CommandTimeout);
    }

    [Theory]
    [InlineData("postgresql://postgres.abc:pass@aws-0-eu-central-1.pooler.supabase.com:5432/postgres", true)]
    [InlineData("postgres://user:pass@localhost:5432/b2b", true)]
    [InlineData("Host=localhost;Port=5432;Database=b2b;Username=postgres;Password=123", true)]
    [InlineData("Server=tcp:foo.database.windows.net,1433;Initial Catalog=B2BTelefonDb;", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsPostgresConnectionString_DetectsProviderAccurately(string? input, bool expected)
    {
        Assert.Equal(expected, DatabaseConfigurationHelper.IsPostgresConnectionString(input));
    }

    [Fact]
    public void Resolve_UsesDefaultConnectionPostgresWhenEnvNotSet()
    {
        IConfiguration config = new TestConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                "postgresql://postgres.xyz:Demo123@aws-0-eu-central-1.pooler.supabase.com:5432/postgres"
        });

        // Ortam değişkeni aktif test sürecinde ayarlıysa onu dikkate alarak yalıtılmış kontrol yap
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION_STRING")) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DATABASE_URL")) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZURE_SQL_CONNECTION_STRING")))
        {
            ResolvedDatabaseConfig resolved = DatabaseConfigurationHelper.Resolve(config);
            Assert.Equal(DatabaseProviderKind.PostgreSql, resolved.Provider);
            Assert.Equal("SupabasePostgreSQL", resolved.ProviderDisplayName);
        }
    }

    private sealed class TestConfiguration(Dictionary<string, string?> values) : IConfiguration
    {
        public string? this[string key]
        {
            get => values.TryGetValue(key, out string? value) ? value : null;
            set => values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => NullChangeToken.Instance;
        public IConfigurationSection GetSection(string key) => new TestConfigurationSection(this, key);
    }

    private sealed class TestConfigurationSection(TestConfiguration root, string path) : IConfigurationSection
    {
        public string? this[string key]
        {
            get => root[$"{path}:{key}"];
            set => root[$"{path}:{key}"] = value;
        }

        public string Key => path.Contains(':') ? path[(path.LastIndexOf(':') + 1)..] : path;
        public string Path => path;
        public string? Value
        {
            get => root[path];
            set => root[path] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => NullChangeToken.Instance;
        public IConfigurationSection GetSection(string key) => new TestConfigurationSection(root, $"{path}:{key}");
    }

    private sealed class NullChangeToken : IChangeToken
    {
        public static readonly NullChangeToken Instance = new();
        public bool HasChanged => false;
        public bool ActiveChangeCallbacks => false;
        public IDisposable RegisterChangeCallback(Action<object?> callback, object? state) => new NoopDisposable();
        private sealed class NoopDisposable : IDisposable { public void Dispose() { } }
    }

    [Fact]
    public void B2BDbContext_WithNpgsql_GeneratesValidPostgresCreateScriptForAllTables()
    {
        var options = new DbContextOptionsBuilder<B2BDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=b2b_design;Username=postgres;Password=test;")
            .Options;

        using var db = new B2BDbContext(options);

        Assert.Equal(16, db.Model.GetEntityTypes().Count());

        string sql = db.Database.GenerateCreateScript();

        Assert.Contains("CREATE TABLE \"Roles\"", sql);
        Assert.Contains("CREATE TABLE \"Orders\"", sql);
        Assert.Contains("CREATE TABLE \"Shipments\"", sql);
        Assert.Contains("CREATE TABLE \"ProductPhoneBrands\"", sql);
        Assert.Contains("numeric(18,2)", sql);
    }
}
