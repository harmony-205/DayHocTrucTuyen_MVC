using System.Security.Claims;
using System.Text.Json;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Payment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.Payment.Controllers;

[Area("Payment")]
[Route("payment/momo")]
public class MomoController : Controller
{
    private const long MinDepositAmount = 10_000;
    private const long MaxDepositAmount = 50_000_000;

    private readonly DayHocTrucTuyenContext _context;
    private readonly IMomoPaymentService _momoService;
    private readonly IWebHostEnvironment _env;

    public MomoController(
        DayHocTrucTuyenContext context,
        IMomoPaymentService momoService,
        IWebHostEnvironment env)
    {
        _context = context;
        _momoService = momoService;
        _env = env;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    private string? BuildAbsoluteUrl(string relativePath)
    {
        if (Request == null || !Request.Host.HasValue)
            return null;
        return $"{Request.Scheme}://{Request.Host}{relativePath}";
    }

    // ==================== 1. NẠP TIỀN VÀO VÍ QUA MOMO (/payment/momo/Pay) ====================

    [Authorize]
    [RequirePermission(PermissionCodes.PaymentsUse)]
    [HttpGet("Pay")]
    public async Task<IActionResult> Pay(long? amount = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var vi = await _context.ViNguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.MaNd == currentUserId);

        var soDu = vi?.SoDu ?? 0m;
        var vm = new MomoPayVM
        {
            SoDuHienTai = soDu,
            SoDuFormatted = NguoiDung.DinhDangTienTe(soDu),
            SuggestedAmount = amount.HasValue && amount.Value >= MinDepositAmount && amount.Value <= MaxDepositAmount
                ? amount.Value
                : 50_000,
            IsMomoConfigured = _momoService.IsConfigured(),
            IsDevelopment = _env.IsDevelopment()
        };

        ViewData["PageTitle"] = "Nạp tiền qua MoMo";
        return View("Pay", vm);
    }

    [Authorize]
    [RequirePermission(PermissionCodes.PaymentsUse)]
    [HttpPost("Pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayPost(long amount)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        if (amount < MinDepositAmount || amount > MaxDepositAmount)
        {
            if (TempData != null)
                TempData["WalletError"] = $"Số tiền nạp phải từ {NguoiDung.DinhDangTienTe(MinDepositAmount)} đến {NguoiDung.DinhDangTienTe(MaxDepositAmount)}.";
            return Redirect("/user/manage/Index");
        }

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId && u.TrangThai);
        if (user == null)
            return Forbid();

        var orderInfo = $"Nạp {NguoiDung.DinhDangTienTe(amount)} vào ví tài khoản {user.MaNd}";
        var result = await _momoService.CreatePaymentAsync(new MomoCreatePaymentInput
        {
            Type = "DEPOSIT",
            MaNd = currentUserId,
            Amount = amount,
            OrderInfo = orderInfo,
            OverrideReturnUrl = BuildAbsoluteUrl("/payment/momo/ReturnUrl"),
            OverrideNotifyUrl = BuildAbsoluteUrl("/payment/momo/SavePay")
        });

        if (result.UsedDevFallback && result.SimulatedSuccessIpn != null)
        {
            ViewData["PageTitle"] = "Mô phỏng MoMo Sandbox (Development)";
            return View("DevSandbox", BuildDevSandboxVM("DEPOSIT", orderInfo, amount, result));
        }

        if (result.Success && !string.IsNullOrWhiteSpace(result.PayUrl))
        {
            return Redirect(result.PayUrl);
        }

        if (TempData != null)
            TempData["WalletError"] = result.ErrorMessage ?? "Không thể khởi tạo giao dịch thanh toán MoMo.";

        return Redirect("/user/manage/Index");
    }

    // ==================== 2. MUA GÓI NÂNG CẤP QUA MOMO (/payment/momo/Upgrade) ====================

    [Authorize]
    [RequirePermission(PermissionCodes.PaymentsUse)]
    [HttpGet("Upgrade")]
    [HttpPost("Upgrade")]
    public async Task<IActionResult> Upgrade(string? maGoi)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        if (string.IsNullOrWhiteSpace(maGoi))
        {
            if (TempData != null)
                TempData["UpgradeError"] = "Vui lòng chọn gói nâng cấp cần thanh toán.";
            return Redirect("/account/Upgrade");
        }

        var normalizedCode = maGoi.Trim().ToUpperInvariant();
        var goi = await _context.GoiNangCaps
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.MaGoi.ToUpper() == normalizedCode);

        if (goi == null)
        {
            if (TempData != null)
                TempData["UpgradeError"] = "Không tìm thấy gói nâng cấp bạn đã chọn.";
            return Redirect("/account/Upgrade");
        }

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId && u.TrangThai);
        if (user == null)
            return Forbid();

        var amount = (long)goi.GiaTien;
        var orderInfo = $"Nâng cấp tài khoản gói {goi.TenGoi} ({goi.DinhDangHieuLuc()})";
        var result = await _momoService.CreatePaymentAsync(new MomoCreatePaymentInput
        {
            Type = "UPGRADE",
            MaNd = currentUserId,
            MaGoi = goi.MaGoi,
            Amount = amount,
            OrderInfo = orderInfo,
            OverrideReturnUrl = BuildAbsoluteUrl("/payment/momo/ReturnUrl"),
            OverrideNotifyUrl = BuildAbsoluteUrl("/payment/momo/SavePay")
        });

        if (result.UsedDevFallback && result.SimulatedSuccessIpn != null)
        {
            ViewData["PageTitle"] = "Mô phỏng MoMo Sandbox (Development)";
            return View("DevSandbox", BuildDevSandboxVM("UPGRADE", orderInfo, amount, result));
        }

        if (result.Success && !string.IsNullOrWhiteSpace(result.PayUrl))
        {
            return Redirect(result.PayUrl);
        }

        if (TempData != null)
            TempData["UpgradeError"] = result.ErrorMessage ?? "Không thể khởi tạo thanh toán MoMo cho gói nâng cấp.";

        return Redirect("/account/Upgrade");
    }

    // ==================== 3. WEBHOOK IPN TỪ MOMO (/payment/momo/SavePay) ====================

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [HttpPost("SavePay")]
    public async Task<IActionResult> SavePay([FromBody] MomoIpnPayload? payload)
    {
        if (payload == null || string.IsNullOrWhiteSpace(payload.OrderId))
        {
            return BadRequest(new { resultCode = 98, message = "Dữ liệu IPN không hợp lệ." });
        }

        // Bước 1: Kiểm tra chữ ký HMAC-SHA256 bắt buộc (chống giả mạo IPN cộng tiền trái phép)
        if (!_momoService.VerifyIpnSignature(payload))
        {
            return BadRequest(new { resultCode = 99, message = "Chữ ký HMAC-SHA256 không hợp lệ." });
        }

        // Bước 2: Chỉ cộng tiền / kích hoạt gói khi MoMo trả resultCode == 0 (thành công)
        if (payload.ResultCode != 0)
        {
            return Ok(new
            {
                resultCode = payload.ResultCode,
                processed = false,
                message = "Giao dịch chưa thành công hoặc đã bị hủy, không thay đổi số dư."
            });
        }

        if (payload.Amount <= 0)
        {
            return BadRequest(new { resultCode = 97, message = "Số tiền giao dịch không hợp lệ." });
        }

        // Bước 3: Giải mã ExtraData để xác định loại giao dịch (DEPOSIT / UPGRADE), MaNd & MaGoi
        if (!_momoService.TryDecodeExtraData(payload.ExtraData, out var extra) || extra == null)
        {
            return BadRequest(new { resultCode = 96, message = "Không thể giải mã thông tin giao dịch (extraData)." });
        }

        var user = await _context.NguoiDungs
            .Include(u => u.ViNguoiDung)
            .Include(u => u.TrangThaiNangCap)
            .FirstOrDefaultAsync(u => u.MaNd == extra.MaNd);

        if (user == null)
        {
            return NotFound(new { resultCode = 95, message = "Không tìm thấy người dùng tương ứng với giao dịch." });
        }

        // Bước 4: Kiểm tra Idempotency theo OrderId (tránh cộng tiền trùng khi MoMo retry IPN)
        var orderTag = $"[MoMo:{payload.OrderId}]";
        var alreadyProcessed = await _context.LichSuGiaoDichs
            .AnyAsync(l => l.MaNd == user.MaNd && l.GhiChu != null && l.GhiChu.Contains(orderTag));

        if (alreadyProcessed)
        {
            return Ok(new
            {
                resultCode = 0,
                processed = false,
                alreadyProcessed = true,
                orderId = payload.OrderId,
                message = "Giao dịch này đã được ghi nhận trước đó."
            });
        }

        var now = DateTime.Now;
        while (await _context.LichSuGiaoDichs.AnyAsync(l => l.MaNd == user.MaNd && l.ThoiGian == now))
        {
            now = now.AddMilliseconds(1);
        }

        // Đảm bảo người dùng có bản ghi Ví
        var vi = user.ViNguoiDung;
        if (vi == null)
        {
            vi = new ViNguoiDung
            {
                MaNd = user.MaNd,
                SoDu = 0m,
                NgayMo = now,
                TrangThai = true
            };
            _context.ViNguoiDungs.Add(vi);
        }

        var amountDecimal = (decimal)payload.Amount;

        if (string.Equals(extra.Type, "UPGRADE", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(extra.MaGoi))
                return BadRequest(new { resultCode = 94, message = "Thiếu mã gói nâng cấp trong extraData." });

            var normalizedGoi = extra.MaGoi.Trim().ToUpperInvariant();
            var goi = await _context.GoiNangCaps
                .FirstOrDefaultAsync(g => g.MaGoi.ToUpper() == normalizedGoi);

            if (goi == null)
                return NotFound(new { resultCode = 93, message = "Không tìm thấy gói nâng cấp." });

            if (amountDecimal < goi.GiaTien)
                return BadRequest(new { resultCode = 92, message = "Số tiền thanh toán nhỏ hơn giá gói nâng cấp." });

            if (user.TrangThaiNangCap == null)
            {
                _context.TrangThaiNangCaps.Add(new TrangThaiNangCap
                {
                    MaNd = user.MaNd,
                    MaGoi = goi.MaGoi,
                    NgayDangKy = now
                });
            }
            else
            {
                user.TrangThaiNangCap.MaGoi = goi.MaGoi;
                user.TrangThaiNangCap.NgayDangKy = now;
            }

            _context.LichSuGiaoDichs.Add(new LichSuGiaoDich
            {
                MaNd = user.MaNd,
                ThoiGian = now,
                ThuVao = false,
                SoTien = amountDecimal,
                SoDu = vi.SoDu,
                GhiChu = $"Nâng cấp tài khoản với gói: {goi.TenGoi} qua MoMo {orderTag}"
            });

            var maTb = await _context.SinhMaThongBaoMoiAsync();
            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = user.MaNd,
                ThoiGian = now,
                LoaiTb = "UPGRADE",
                TieuDe = $"Nâng cấp gói {goi.TenGoi} thành công",
                NoiDung = $"Đã kích hoạt gói {goi.TenGoi} ({goi.DinhDangHieuLuc()}) qua MoMo ({NguoiDung.DinhDangTienTe(amountDecimal)}).",
                TrangThai = false,
                LienKet = $"/profile/info/{user.MaNd}"
            });
        }
        else
        {
            var lichSu = vi.CongTien(amountDecimal, $"Nạp {amountDecimal:N0} VNĐ vào tài khoản. {orderTag}", now);
            _context.LichSuGiaoDichs.Add(lichSu);

            var maTb = await _context.SinhMaThongBaoMoiAsync();
            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = user.MaNd,
                ThoiGian = now,
                LoaiTb = "DEPOSIT",
                TieuDe = "Nạp tiền ví MoMo thành công",
                NoiDung = $"Ví của bạn vừa được cộng {NguoiDung.DinhDangTienTe(amountDecimal)}. Số dư mới: {vi.DinhDangSoDu()}.",
                TrangThai = false,
                LienKet = "/user/manage/Index"
            });
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            resultCode = 0,
            processed = true,
            orderId = payload.OrderId,
            soDuMoi = vi.SoDu,
            message = "Xử lý IPN MoMo thành công."
        });
    }

    // ==================== 4. TRANG KẾT QUẢ CHUYỂN HƯỚNG SAU THANH TOÁN ====================

    [Authorize]
    [HttpGet("ReturnUrl")]
    [HttpGet("Return")]
    public IActionResult ReturnUrl(string? orderId = null, long amount = 0, int resultCode = 0, string? message = null)
    {
        var success = resultCode == 0;
        var vm = new MomoReturnResultVM
        {
            Success = success,
            OrderId = orderId ?? string.Empty,
            Amount = amount,
            AmountFormatted = NguoiDung.DinhDangTienTe(amount),
            ResultCode = resultCode,
            Message = string.IsNullOrWhiteSpace(message)
                ? (success ? "Giao dịch thanh toán MoMo đã được ghi nhận thành công!" : "Giao dịch thanh toán đã bị hủy hoặc không thành công.")
                : message
        };

        ViewData["PageTitle"] = success ? "Thanh toán thành công" : "Thanh toán chưa hoàn tất";
        return View("ReturnResult", vm);
    }

    private static MomoDevSandboxVM BuildDevSandboxVM(
        string type,
        string orderInfo,
        long amount,
        MomoCreatePaymentResult result)
    {
        return new MomoDevSandboxVM
        {
            OrderId = result.OrderId,
            RequestId = result.RequestId,
            TransactionType = type,
            OrderInfo = orderInfo,
            Amount = amount,
            AmountFormatted = NguoiDung.DinhDangTienTe(amount),
            CreateSignature = result.Signature,
            IpnPayloadJson = JsonSerializer.Serialize(result.SimulatedSuccessIpn),
            ReturnUrl = $"/payment/momo/ReturnUrl?orderId={Uri.EscapeDataString(result.OrderId)}&amount={amount}"
        };
    }
}
