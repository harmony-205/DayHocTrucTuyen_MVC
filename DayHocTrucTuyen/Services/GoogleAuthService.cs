using System.Net.Http.Headers;
using System.Text.Json;

namespace DayHocTrucTuyen.Services;

public record GoogleUserProfile(string Email, string? HoLot, string? Ten, string? ImgAvt);

public record GoogleTokenVerificationResult(bool Success, GoogleUserProfile? Profile, string ErrorMessage);

public interface IGoogleAuthService
{
    bool IsConfigured();
    Task<GoogleTokenVerificationResult> VerifyTokenAsync(string? accessToken, string? idToken, CancellationToken cancellationToken = default);
}

/// <summary>
/// Xác minh token Google trực tiếp từ phía Server thông qua IHttpClientFactory:
/// - Kiểm tra chữ ký / tính hợp lệ của token với endpoint tokeninfo của Google.
/// - Đối chiếu chính xác audience (aud/azp) khớp GoogleAuth:ClientId để chống Confused Deputy.
/// - Đọc thông tin email (bắt buộc email_verified = true), họ tên, ảnh đại diện trực tiếp từ Google, tuyệt đối không tin dữ liệu email thô từ client.
/// </summary>
public class GoogleAuthService : IGoogleAuthService
{
    public const string HttpClientName = "GoogleAuth";
    private const string DefaultTokenInfoEndpoint = "https://oauth2.googleapis.com/tokeninfo";
    private const string DefaultUserInfoEndpoint = "https://www.googleapis.com/oauth2/v3/userinfo";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleAuthService> _logger;

    public GoogleAuthService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GoogleAuthService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public bool IsConfigured()
    {
        var clientId = _configuration["GoogleAuth:ClientId"];
        return !string.IsNullOrWhiteSpace(clientId)
            && !clientId.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<GoogleTokenVerificationResult> VerifyTokenAsync(
        string? accessToken,
        string? idToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessToken) && string.IsNullOrWhiteSpace(idToken))
        {
            return new GoogleTokenVerificationResult(false, null, "Thiếu token xác thực từ Google.");
        }

        if (!IsConfigured())
        {
            return new GoogleTokenVerificationResult(false, null, "Hệ thống chưa cấu hình GoogleAuth:ClientId hợp lệ.");
        }

        var expectedClientId = _configuration["GoogleAuth:ClientId"]!.Trim();
        var tokenInfoEndpoint = _configuration["GoogleAuth:TokenInfoEndpoint"] ?? DefaultTokenInfoEndpoint;
        var userInfoEndpoint = _configuration["GoogleAuth:UserInfoEndpoint"] ?? DefaultUserInfoEndpoint;

        var client = _httpClientFactory.CreateClient(HttpClientName);

        try
        {
            if (!string.IsNullOrWhiteSpace(idToken))
            {
                return await VerifyIdTokenAsync(client, tokenInfoEndpoint, idToken.Trim(), expectedClientId, cancellationToken);
            }

            return await VerifyAccessTokenAsync(client, tokenInfoEndpoint, userInfoEndpoint, accessToken!.Trim(), expectedClientId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Lỗi khi gọi máy chủ Google để xác minh token.");
            return new GoogleTokenVerificationResult(false, null, "Không thể xác minh token Google với máy chủ xác thực.");
        }
    }

    private static async Task<GoogleTokenVerificationResult> VerifyIdTokenAsync(
        HttpClient client,
        string tokenInfoEndpoint,
        string idToken,
        string expectedClientId,
        CancellationToken ct)
    {
        var url = $"{tokenInfoEndpoint}?id_token={Uri.EscapeDataString(idToken)}";
        using var response = await client.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
        {
            return new GoogleTokenVerificationResult(false, null, "Google ID Token không hợp lệ hoặc đã hết hạn.");
        }

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = doc.RootElement;

        var aud = GetString(root, "aud");
        if (!string.Equals(aud, expectedClientId, StringComparison.Ordinal))
        {
            return new GoogleTokenVerificationResult(false, null, "Token Google không thuộc ứng dụng này (sai aud/ClientId).");
        }

        if (!IsEmailVerified(root))
        {
            return new GoogleTokenVerificationResult(false, null, "Email Google chưa được xác minh (email_verified = false).");
        }

        var email = GetString(root, "email")?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            return new GoogleTokenVerificationResult(false, null, "Token Google không chứa thông tin email.");
        }

        var profile = ExtractProfile(root, email);
        return new GoogleTokenVerificationResult(true, profile, string.Empty);
    }

    private static async Task<GoogleTokenVerificationResult> VerifyAccessTokenAsync(
        HttpClient client,
        string tokenInfoEndpoint,
        string userInfoEndpoint,
        string accessToken,
        string expectedClientId,
        CancellationToken ct)
    {
        // Bước 1: Kiểm tra access_token qua tokeninfo để chắc chắn aud/azp khớp ClientId của ứng dụng
        var tokenInfoUrl = $"{tokenInfoEndpoint}?access_token={Uri.EscapeDataString(accessToken)}";
        using (var tokenInfoRes = await client.GetAsync(tokenInfoUrl, ct))
        {
            if (!tokenInfoRes.IsSuccessStatusCode)
            {
                return new GoogleTokenVerificationResult(false, null, "Google Access Token không hợp lệ hoặc đã hết hạn.");
            }

            using var tokenDoc = await JsonDocument.ParseAsync(await tokenInfoRes.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var tokenRoot = tokenDoc.RootElement;

            var aud = GetString(tokenRoot, "aud");
            var azp = GetString(tokenRoot, "azp");
            bool audienceMatches = string.Equals(aud, expectedClientId, StringComparison.Ordinal)
                || string.Equals(azp, expectedClientId, StringComparison.Ordinal);

            if (!audienceMatches)
            {
                return new GoogleTokenVerificationResult(false, null, "Access Token Google không được cấp cho ứng dụng này (sai aud/ClientId).");
            }
        }

        // Bước 2: Gọi Google userinfo API từ phía Server bằng Bearer access_token đã xác minh
        using var userInfoReq = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
        userInfoReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var userInfoRes = await client.SendAsync(userInfoReq, ct);
        if (!userInfoRes.IsSuccessStatusCode)
        {
            return new GoogleTokenVerificationResult(false, null, "Không thể lấy hồ sơ xác thực từ Google userinfo.");
        }

        using var userDoc = await JsonDocument.ParseAsync(await userInfoRes.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var userRoot = userDoc.RootElement;

        if (!IsEmailVerified(userRoot))
        {
            return new GoogleTokenVerificationResult(false, null, "Email Google chưa được xác minh (email_verified = false).");
        }

        var email = GetString(userRoot, "email")?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            return new GoogleTokenVerificationResult(false, null, "Hồ sơ Google không trả về địa chỉ email.");
        }

        var profile = ExtractProfile(userRoot, email);
        return new GoogleTokenVerificationResult(true, profile, string.Empty);
    }

    private static GoogleUserProfile ExtractProfile(JsonElement root, string email)
    {
        var familyName = GetString(root, "family_name")?.Trim();
        var givenName = GetString(root, "given_name")?.Trim();
        var fullName = GetString(root, "name")?.Trim();
        var picture = GetString(root, "picture")?.Trim();

        var ten = !string.IsNullOrWhiteSpace(givenName)
            ? givenName
            : (!string.IsNullOrWhiteSpace(fullName) ? fullName : email.Split('@')[0]);

        return new GoogleUserProfile(email, string.IsNullOrWhiteSpace(familyName) ? null : familyName, ten, picture);
    }

    private static string? GetString(JsonElement element, string propName)
    {
        if (!element.TryGetProperty(propName, out var prop))
            return null;

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }

    private static bool IsEmailVerified(JsonElement element)
    {
        if (!element.TryGetProperty("email_verified", out var prop))
            return false;

        return prop.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.String => string.Equals(prop.GetString(), "true", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
}
