using Microsoft.Extensions.Configuration;
using Npgsql;

namespace DayHocTrucTuyen.Data;

/// <summary>
/// Hỗ trợ cấu hình CSDL đa nhà cung cấp (SQL Server cho Local / Docker Compose và PostgreSQL / Neon cho Vercel).
/// </summary>
public static class DatabaseConnectionHelper
{
    /// <summary>
    /// Tìm chuỗi kết nối PostgreSQL từ biến môi trường POSTGRES_URL hoặc DATABASE_URL (ưu tiên POSTGRES_URL).
    /// Trả về null nếu không cấu hình (ứng dụng sẽ dùng SQL Server DefaultConnection).
    /// </summary>
    public static string? ResolvePostgresUrl(IConfiguration? configuration = null)
    {
        var candidates = new[]
        {
            configuration?["POSTGRES_URL"],
            Environment.GetEnvironmentVariable("POSTGRES_URL"),
            configuration?["DATABASE_URL"],
            Environment.GetEnvironmentVariable("DATABASE_URL")
        };

        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
                return candidate.Trim();
        }

        return null;
    }

    /// <summary>
    /// Chuyển đổi URI chuẩn postgres:// hoặc postgresql:// (Neon Postgres / Vercel Marketplace)
    /// hoặc chuỗi kết nối Npgsql dạng key=value thành chuỗi kết nối Npgsql hợp lệ có SSL Require.
    /// </summary>
    public static string NormalizePostgresConnectionString(string rawConnectionString)
    {
        if (string.IsNullOrWhiteSpace(rawConnectionString))
            throw new ArgumentException("Chuỗi kết nối PostgreSQL không được để trống.", nameof(rawConnectionString));

        var trimmed = rawConnectionString.Trim();

        if (trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(trimmed);
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
                SslMode = SslMode.Require
            };

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var separatorIdx = uri.UserInfo.IndexOf(':');
                if (separatorIdx >= 0)
                {
                    builder.Username = Uri.UnescapeDataString(uri.UserInfo[..separatorIdx]);
                    builder.Password = Uri.UnescapeDataString(uri.UserInfo[(separatorIdx + 1)..]);
                }
                else
                {
                    builder.Username = Uri.UnescapeDataString(uri.UserInfo);
                }
            }

            if (!string.IsNullOrEmpty(uri.Query))
            {
                var query = uri.Query.TrimStart('?');
                foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = pair.Split('=', 2);
                    var key = Uri.UnescapeDataString(kv[0]).Trim();
                    var val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]).Trim() : string.Empty;

                    if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                    {
                        builder.SslMode = ParseSslMode(val);
                    }
                    else if (key.Equals("pooling", StringComparison.OrdinalIgnoreCase)
                             && bool.TryParse(val, out var pooling))
                    {
                        builder.Pooling = pooling;
                    }
                    else if (key.Equals("timeout", StringComparison.OrdinalIgnoreCase)
                             && int.TryParse(val, out var timeout) && timeout > 0)
                    {
                        builder.Timeout = timeout;
                    }
                    else if (key.Equals("commandtimeout", StringComparison.OrdinalIgnoreCase)
                             && int.TryParse(val, out var cmdTimeout) && cmdTimeout >= 0)
                    {
                        builder.CommandTimeout = cmdTimeout;
                    }
                }
            }

            return builder.ConnectionString;
        }

        // Trường hợp chuỗi đã ở dạng key=value của Npgsql
        var kvBuilder = new NpgsqlConnectionStringBuilder(trimmed);
        if (!trimmed.Contains("SSL Mode", StringComparison.OrdinalIgnoreCase)
            && !trimmed.Contains("SslMode", StringComparison.OrdinalIgnoreCase))
        {
            kvBuilder.SslMode = SslMode.Require;
        }

        return kvBuilder.ConnectionString;
    }

    /// <summary>
    /// Kiểm tra ứng dụng có đang chạy trong Docker container hoặc nền tảng Vercel (sau reverse proxy TLS) hay không.
    /// </summary>
    public static bool IsRunningInContainerOrVercel(IConfiguration? configuration = null)
    {
        static bool IsTruthy(string? value) =>
            !string.IsNullOrWhiteSpace(value)
            && (value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("1", StringComparison.OrdinalIgnoreCase));

        return IsTruthy(configuration?["DOTNET_RUNNING_IN_CONTAINER"])
               || IsTruthy(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"))
               || IsTruthy(configuration?["VERCEL"])
               || IsTruthy(Environment.GetEnvironmentVariable("VERCEL"))
               || !string.IsNullOrWhiteSpace(configuration?["VERCEL_ENV"])
               || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VERCEL_ENV"));
    }

    private static SslMode ParseSslMode(string value) => value.ToLowerInvariant() switch
    {
        "disable" => SslMode.Disable,
        "allow" => SslMode.Allow,
        "prefer" => SslMode.Prefer,
        "verify-ca" or "verifyca" => SslMode.VerifyCA,
        "verify-full" or "verifyfull" => SslMode.VerifyFull,
        _ => SslMode.Require
    };
}
