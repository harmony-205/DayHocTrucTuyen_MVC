using DayHocTrucTuyen.Services;

namespace DayHocTrucTuyen.ViewModels.Payment;

public class MomoPayVM
{
    public decimal SoDuHienTai { get; set; }
    public string SoDuFormatted { get; set; } = "0 VNĐ";
    public long SuggestedAmount { get; set; } = 50_000;
    public bool IsMomoConfigured { get; set; }
    public bool IsDevelopment { get; set; }
}

public class MomoDevSandboxVM
{
    public string OrderId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string TransactionType { get; set; } = "DEPOSIT";
    public string OrderInfo { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string AmountFormatted { get; set; } = string.Empty;
    public string CreateSignature { get; set; } = string.Empty;
    public string IpnPayloadJson { get; set; } = string.Empty;
    public string ReturnUrl { get; set; } = "/payment/momo/ReturnUrl";
}

public class MomoReturnResultVM
{
    public bool Success { get; set; }
    public string OrderId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string AmountFormatted { get; set; } = string.Empty;
    public int ResultCode { get; set; }
    public string Message { get; set; } = string.Empty;
}
