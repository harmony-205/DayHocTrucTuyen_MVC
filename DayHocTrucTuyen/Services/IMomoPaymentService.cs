using System.Text.Json.Serialization;

namespace DayHocTrucTuyen.Services;

public sealed class MomoExtraData
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "DEPOSIT"; // DEPOSIT | UPGRADE

    [JsonPropertyName("maNd")]
    public string MaNd { get; set; } = string.Empty;

    [JsonPropertyName("maGoi")]
    public string? MaGoi { get; set; }
}

public sealed class MomoCreatePaymentInput
{
    public string Type { get; set; } = "DEPOSIT";
    public string MaNd { get; set; } = string.Empty;
    public string? MaGoi { get; set; }
    public long Amount { get; set; }
    public string OrderInfo { get; set; } = string.Empty;
    public string? OverrideReturnUrl { get; set; }
    public string? OverrideNotifyUrl { get; set; }
}

public sealed class MomoIpnPayload
{
    [JsonPropertyName("partnerCode")]
    public string PartnerCode { get; set; } = string.Empty;

    [JsonPropertyName("orderId")]
    public string OrderId { get; set; } = string.Empty;

    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("orderInfo")]
    public string OrderInfo { get; set; } = string.Empty;

    [JsonPropertyName("orderType")]
    public string OrderType { get; set; } = "momo_wallet";

    [JsonPropertyName("transId")]
    public long TransId { get; set; }

    [JsonPropertyName("resultCode")]
    public int ResultCode { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("payType")]
    public string PayType { get; set; } = "qr";

    [JsonPropertyName("responseTime")]
    public long ResponseTime { get; set; }

    [JsonPropertyName("extraData")]
    public string ExtraData { get; set; } = string.Empty;

    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;
}

public sealed class MomoCreatePaymentResult
{
    public bool Success { get; set; }
    public bool UsedDevFallback { get; set; }
    public string? PayUrl { get; set; }
    public string OrderId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string ExtraData { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public MomoIpnPayload? SimulatedSuccessIpn { get; set; }
}

public interface IMomoPaymentService
{
    bool IsConfigured();
    string EncodeExtraData(MomoExtraData data);
    bool TryDecodeExtraData(string? extraDataBase64, out MomoExtraData? data);
    string ComputeHmacSha256(string rawData, string secretKey);
    string BuildIpnSignature(MomoIpnPayload payload);
    bool VerifyIpnSignature(MomoIpnPayload payload);
    Task<MomoCreatePaymentResult> CreatePaymentAsync(MomoCreatePaymentInput input, CancellationToken cancellationToken = default);
}
