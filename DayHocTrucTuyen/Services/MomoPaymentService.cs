using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DayHocTrucTuyen.Services;

public sealed class MomoPaymentService : IMomoPaymentService
{
    public const string HttpClientName = "MomoPaymentApi";

    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWebHostEnvironment _env;

    public MomoPaymentService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IWebHostEnvironment env)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _env = env;
    }

    private string PartnerCode => _configuration["MomoAPI:PartnerCode"]?.Trim() ?? string.Empty;
    private string AccessKey => _configuration["MomoAPI:AccessKey"]?.Trim() ?? string.Empty;
    private string SecretKey => _configuration["MomoAPI:SecretKey"]?.Trim() ?? string.Empty;
    private string MomoApiUrl => _configuration["MomoAPI:MomoApiUrl"]?.Trim() ?? string.Empty;
    private string DefaultReturnUrl => _configuration["MomoAPI:ReturnUrl"]?.Trim() ?? "/payment/momo/ReturnUrl";
    private string DefaultNotifyUrl => _configuration["MomoAPI:NotifyUrl"]?.Trim() ?? "/payment/momo/SavePay";
    private string RequestType => _configuration["MomoAPI:RequestType"]?.Trim() ?? "captureWallet";

    public bool IsConfigured()
    {
        static bool IsPlaceholder(string val) =>
            string.IsNullOrWhiteSpace(val)
            || val.StartsWith("MOMO_SANDBOX_", StringComparison.OrdinalIgnoreCase)
            || val.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

        return !IsPlaceholder(PartnerCode)
            && !IsPlaceholder(AccessKey)
            && !IsPlaceholder(SecretKey)
            && Uri.TryCreate(MomoApiUrl, UriKind.Absolute, out _);
    }

    public string EncodeExtraData(MomoExtraData data)
    {
        var json = JsonSerializer.Serialize(data);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    public bool TryDecodeExtraData(string? extraDataBase64, out MomoExtraData? data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(extraDataBase64))
            return false;

        try
        {
            var bytes = Convert.FromBase64String(extraDataBase64.Trim());
            var json = Encoding.UTF8.GetString(bytes);
            data = JsonSerializer.Deserialize<MomoExtraData>(json);
            return data != null && !string.IsNullOrWhiteSpace(data.MaNd);
        }
        catch
        {
            return false;
        }
    }

    public string ComputeHmacSha256(string rawData, string secretKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var messageBytes = Encoding.UTF8.GetBytes(rawData);
        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToHexStringLower(hashBytes);
    }

    public string BuildCreateSignature(
        string accessKey,
        long amount,
        string extraData,
        string ipnUrl,
        string orderId,
        string orderInfo,
        string partnerCode,
        string redirectUrl,
        string requestId,
        string requestType)
    {
        var rawHash =
            $"accessKey={accessKey}" +
            $"&amount={amount}" +
            $"&extraData={extraData}" +
            $"&ipnUrl={ipnUrl}" +
            $"&orderId={orderId}" +
            $"&orderInfo={orderInfo}" +
            $"&partnerCode={partnerCode}" +
            $"&redirectUrl={redirectUrl}" +
            $"&requestId={requestId}" +
            $"&requestType={requestType}";

        return ComputeHmacSha256(rawHash, SecretKey);
    }

    public string BuildIpnSignature(MomoIpnPayload payload)
    {
        var rawHash =
            $"accessKey={AccessKey}" +
            $"&amount={payload.Amount}" +
            $"&extraData={payload.ExtraData}" +
            $"&message={payload.Message}" +
            $"&orderId={payload.OrderId}" +
            $"&orderInfo={payload.OrderInfo}" +
            $"&orderType={payload.OrderType}" +
            $"&partnerCode={payload.PartnerCode}" +
            $"&payType={payload.PayType}" +
            $"&requestId={payload.RequestId}" +
            $"&responseTime={payload.ResponseTime}" +
            $"&resultCode={payload.ResultCode}" +
            $"&transId={payload.TransId}";

        return ComputeHmacSha256(rawHash, SecretKey);
    }

    public bool VerifyIpnSignature(MomoIpnPayload payload)
    {
        if (payload == null
            || string.IsNullOrWhiteSpace(payload.Signature)
            || string.IsNullOrWhiteSpace(SecretKey)
            || string.IsNullOrWhiteSpace(AccessKey))
        {
            return false;
        }

        if (!string.Equals(payload.PartnerCode, PartnerCode, StringComparison.Ordinal))
            return false;

        var expectedSignature = BuildIpnSignature(payload);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);
        var actualBytes = Encoding.UTF8.GetBytes(payload.Signature.Trim().ToLowerInvariant());

        if (expectedBytes.Length != actualBytes.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    public async Task<MomoCreatePaymentResult> CreatePaymentAsync(
        MomoCreatePaymentInput input,
        CancellationToken cancellationToken = default)
    {
        var prefix = string.Equals(input.Type, "UPGRADE", StringComparison.OrdinalIgnoreCase)
            ? $"UPG_{input.MaNd}_{input.MaGoi}"
            : $"DEP_{input.MaNd}";

        var randomHex = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(3));
        var orderId = $"{prefix}_{DateTime.UtcNow:yyyyMMddHHmmss}_{randomHex}";
        var requestId = Guid.NewGuid().ToString("N");
        var extraData = EncodeExtraData(new MomoExtraData
        {
            Type = input.Type.ToUpperInvariant(),
            MaNd = input.MaNd,
            MaGoi = input.MaGoi
        });

        var redirectUrl = string.IsNullOrWhiteSpace(input.OverrideReturnUrl) ? DefaultReturnUrl : input.OverrideReturnUrl;
        var ipnUrl = string.IsNullOrWhiteSpace(input.OverrideNotifyUrl) ? DefaultNotifyUrl : input.OverrideNotifyUrl;

        var signature = BuildCreateSignature(
            AccessKey,
            input.Amount,
            extraData,
            ipnUrl,
            orderId,
            input.OrderInfo,
            PartnerCode,
            redirectUrl,
            requestId,
            RequestType);

        // Chế độ Dev Fallback khi đang chạy Development và chưa điền khóa MoMo thật
        if (!IsConfigured())
        {
            if (_env.IsDevelopment())
            {
                var devIpn = new MomoIpnPayload
                {
                    PartnerCode = PartnerCode,
                    OrderId = orderId,
                    RequestId = requestId,
                    Amount = input.Amount,
                    OrderInfo = input.OrderInfo,
                    OrderType = "momo_wallet",
                    TransId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    ResultCode = 0,
                    Message = "Thành công (Dev Sandbox).",
                    PayType = "qr",
                    ResponseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    ExtraData = extraData
                };
                devIpn.Signature = BuildIpnSignature(devIpn);

                return new MomoCreatePaymentResult
                {
                    Success = true,
                    UsedDevFallback = true,
                    OrderId = orderId,
                    RequestId = requestId,
                    ExtraData = extraData,
                    Signature = signature,
                    SimulatedSuccessIpn = devIpn
                };
            }

            return new MomoCreatePaymentResult
            {
                Success = false,
                UsedDevFallback = false,
                OrderId = orderId,
                RequestId = requestId,
                ErrorMessage = "Cổng thanh toán MoMo chưa được cấu hình khóa thật trong appsettings.json."
            };
        }

        // Gọi MoMo v2 Gateway API thật
        var payload = new
        {
            partnerCode = PartnerCode,
            partnerName = "DayHocTrucTuyen",
            storeId = "DayHocTrucTuyenStore",
            requestId,
            amount = input.Amount,
            orderId,
            orderInfo = input.OrderInfo,
            redirectUrl,
            ipnUrl,
            lang = "vi",
            extraData,
            requestType = RequestType,
            signature
        };

        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(MomoApiUrl, content, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new MomoCreatePaymentResult
                {
                    Success = false,
                    OrderId = orderId,
                    RequestId = requestId,
                    ErrorMessage = $"MoMo API trả về mã lỗi HTTP {(int)response.StatusCode}."
                };
            }

            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;
            var resultCode = root.TryGetProperty("resultCode", out var rc) ? rc.GetInt32() : -1;
            var payUrl = root.TryGetProperty("payUrl", out var urlProp) ? urlProp.GetString() : null;
            var message = root.TryGetProperty("message", out var msgProp) ? msgProp.GetString() : "Không thể khởi tạo giao dịch MoMo.";

            if (resultCode == 0 && !string.IsNullOrWhiteSpace(payUrl))
            {
                return new MomoCreatePaymentResult
                {
                    Success = true,
                    UsedDevFallback = false,
                    PayUrl = payUrl,
                    OrderId = orderId,
                    RequestId = requestId,
                    ExtraData = extraData,
                    Signature = signature
                };
            }

            return new MomoCreatePaymentResult
            {
                Success = false,
                OrderId = orderId,
                RequestId = requestId,
                ErrorMessage = message
            };
        }
        catch (Exception ex)
        {
            return new MomoCreatePaymentResult
            {
                Success = false,
                OrderId = orderId,
                RequestId = requestId,
                ErrorMessage = $"Lỗi kết nối tới cổng thanh toán MoMo: {ex.Message}"
            };
        }
    }
}
