using DayHocTrucTuyen.Data;
using DayHocTrucTuyen.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace DayHocTrucTuyen.Tests;

/// <summary>
/// Unit Test chuẩn AAA kiểm chứng khả năng hỗ trợ song song PostgreSQL (Neon / Vercel)
/// mà không làm ảnh hưởng đến cấu hình SQL Server cục bộ.
/// </summary>
public class PostgresSupportTests
{
    [Fact]
    public void NormalizePostgresConnectionString_UriNeonCoQueryParams_ChuyenSangNpgsqlSslRequire()
    {
        // Arrange
        const string neonUri =
            "postgres://neondb_owner:p%40ss%232026@ep-cool-breeze-123456.ap-southeast-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

        // Act
        var connStr = DatabaseConnectionHelper.NormalizePostgresConnectionString(neonUri);
        var parsed = new NpgsqlConnectionStringBuilder(connStr);

        // Assert
        Assert.Equal("ep-cool-breeze-123456.ap-southeast-1.aws.neon.tech", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("neondb", parsed.Database);
        Assert.Equal("neondb_owner", parsed.Username);
        Assert.Equal("p@ss#2026", parsed.Password);
        Assert.Equal(SslMode.Require, parsed.SslMode);
    }

    [Fact]
    public void NormalizePostgresConnectionString_PostgresqlUriCoCongRieng_GiuDungPortVaSslRequire()
    {
        // Arrange
        const string uri = "postgresql://admin:secret@db.example.com:6543/dayhoc_db";

        // Act
        var connStr = DatabaseConnectionHelper.NormalizePostgresConnectionString(uri);
        var parsed = new NpgsqlConnectionStringBuilder(connStr);

        // Assert
        Assert.Equal("db.example.com", parsed.Host);
        Assert.Equal(6543, parsed.Port);
        Assert.Equal("dayhoc_db", parsed.Database);
        Assert.Equal("admin", parsed.Username);
        Assert.Equal("secret", parsed.Password);
        Assert.Equal(SslMode.Require, parsed.SslMode);
    }

    [Theory]
    [InlineData("Host=localhost;Database=dayhoc;Username=pg;Password=123", SslMode.Require)]
    [InlineData("Host=localhost;Database=dayhoc;Username=pg;Password=123;SSL Mode=Disable", SslMode.Disable)]
    public void NormalizePostgresConnectionString_ChuoiKeyValue_TuDongBoSungHoacGiuNguyenSslMode(
        string input,
        SslMode expectedSslMode)
    {
        // Arrange & Act
        var connStr = DatabaseConnectionHelper.NormalizePostgresConnectionString(input);
        var parsed = new NpgsqlConnectionStringBuilder(connStr);

        // Assert
        Assert.Equal(expectedSslMode, parsed.SslMode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizePostgresConnectionString_RongHoacNull_NemArgumentException(string? raw)
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() => DatabaseConnectionHelper.NormalizePostgresConnectionString(raw!));
    }

    [Fact]
    public void ResolvePostgresUrl_UuTienPostgresUrlTruocDatabaseUrl()
    {
        // Arrange
        var cfgBoth = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["POSTGRES_URL"] = "postgres://u1:p1@host1/db1",
                ["DATABASE_URL"] = "postgres://u2:p2@host2/db2"
            })
            .Build();

        var cfgOnlyDbUrl = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgres://u2:p2@host2/db2"
            })
            .Build();

        // Act
        var fromBoth = DatabaseConnectionHelper.ResolvePostgresUrl(cfgBoth);
        var fromDbUrl = DatabaseConnectionHelper.ResolvePostgresUrl(cfgOnlyDbUrl);

        // Assert
        Assert.Equal("postgres://u1:p1@host1/db1", fromBoth);
        Assert.Equal("postgres://u2:p2@host2/db2", fromDbUrl);
    }

    [Theory]
    [InlineData("DOTNET_RUNNING_IN_CONTAINER", "true", true)]
    [InlineData("VERCEL", "1", true)]
    [InlineData("VERCEL_ENV", "production", true)]
    [InlineData("DOTNET_RUNNING_IN_CONTAINER", "false", false)]
    public void IsRunningInContainerOrVercel_NhanDienDungMoiTruongContainerVaVercel(
        string key,
        string value,
        bool expected)
    {
        // Arrange
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

        // Act
        var actual = DatabaseConnectionHelper.IsRunningInContainerOrVercel(cfg);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void DayHocTrucTuyenContext_KhiChayNpgsql_ChuyenDatetimeSangTimestampWithoutTimeZoneVaSinhDu30Bang()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseNpgsql("Host=localhost;Database=dayhoc_npgsql_check;Username=postgres;Password=postgres")
            .Options;

        using var ctx = new DayHocTrucTuyenContext(options);

        // Act
        var ddl = ctx.Database.GenerateCreateScript();
        var entityCount = ctx.Model.GetEntityTypes().Count();

        // Assert
        Assert.Equal(30, entityCount);
        Assert.Contains("timestamp without time zone", ddl, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("datetime2", ddl, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" datetime", ddl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"NguoiDung\"", ddl);
        Assert.Contains("\"Permission\"", ddl);
        Assert.Contains("\"VaiTroQuyen\"", ddl);
        Assert.Contains("GENERATED BY DEFAULT AS IDENTITY", ddl, StringComparison.OrdinalIgnoreCase);
    }
}
