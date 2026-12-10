using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.User.Controllers;

[Area("User")]
[Authorize]
[Route("user/vi")]
public class ViController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public ViController(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>
    /// Kiểm tra nhanh số dư khả dụng trong ViNguoiDung của chính người dùng đang đăng nhập.
    /// </summary>
    [HttpGet("checkSoDu")]
    public async Task<IActionResult> CheckSoDu()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var vi = await _context.ViNguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.MaNd == currentUserId);

        if (vi == null)
        {
            return Json(new
            {
                success = true,
                soDu = 0m,
                soDuFormatted = "0 VNĐ",
                trangThai = false
            });
        }

        return Json(new
        {
            success = true,
            soDu = vi.SoDu,
            soDuFormatted = vi.DinhDangSoDu(),
            trangThai = vi.TrangThai
        });
    }

    /// <summary>
    /// Tạo yêu cầu rút tiền (YeuCauThanhToan): kiểm tra chặt vai trò Giáo viên/Admin phía Server,
    /// tạm trừ ngay số dư ví để chống rút trùng vượt số dư, ghi LichSuGiaoDich và đặt trạng thái chờ Admin duyệt (0).
    /// </summary>
    [Authorize(Roles = "Teacher,Admin")]
    [RequirePermission(PermissionCodes.PaymentsUse)]
    [HttpPost("ycRutTien")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> YcRutTien([FromForm] WithdrawRequestVM model)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .Include(u => u.ViNguoiDung)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null || !user.TrangThai)
            return Forbid();

        // Phòng thủ nhiều lớp: chỉ Giáo viên (hoặc Admin) mới được phép tạo yêu cầu rút tiền
        if (!user.LaGiaoVien && !user.LaAdmin)
            return Forbid();

        if (!ModelState.IsValid)
        {
            var err = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                ?? "Thông tin yêu cầu rút tiền không hợp lệ.";
            return BadRequest(new { success = false, message = err });
        }

        var vi = user.ViNguoiDung;
        if (vi == null || !vi.TrangThai)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ví điện tử của bạn hiện chưa kích hoạt hoặc đang bị khóa."
            });
        }

        if (!vi.DuSoDu(model.SoTien))
        {
            return BadRequest(new
            {
                success = false,
                message = $"Số dư ví hiện tại ({vi.DinhDangSoDu()}) không đủ để rút {NguoiDung.DinhDangTienTe(model.SoTien)}."
            });
        }

        var loai = model.LoaiThanhToan.Trim();
        var soTaiKhoan = model.SoTaiKhoan.Trim();
        var now = DateTime.Now;

        // Tránh trùng khóa chính kép (Ma_ND, Thoi_Gian) nếu người dùng gửi liên tiếp trong cùng millisecond
        while (await _context.YeuCauThanhToans.AnyAsync(y => y.MaNd == currentUserId && y.ThoiGian == now)
            || await _context.LichSuGiaoDichs.AnyAsync(l => l.MaNd == currentUserId && l.ThoiGian == now))
        {
            now = now.AddMilliseconds(1);
        }

        // Tạm trừ ngay số dư ví theo quy tắc nghiệp vụ CLAUDE.md #6.1.2
        var lichSu = vi.TruTien(model.SoTien, $"Thực hiện rút tiền về tài khoản {loai}", now);
        _context.LichSuGiaoDichs.Add(lichSu);

        var yeuCau = new YeuCauThanhToan
        {
            MaNd = currentUserId,
            ThoiGian = now,
            LoaiThanhToan = loai,
            SoTaiKhoan = soTaiKhoan,
            SoTien = model.SoTien,
            TrangThai = 0, // 0: Đang chờ Admin xử lý
            GhiChu = string.IsNullOrWhiteSpace(model.GhiChu) ? null : model.GhiChu.Trim()
        };
        _context.YeuCauThanhToans.Add(yeuCau);

        var maTb = await _context.SinhMaThongBaoMoiAsync();
        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = currentUserId,
            ThoiGian = now,
            LoaiTb = "WITHDRAW",
            TieuDe = "Đã gửi yêu cầu rút tiền",
            NoiDung = $"Yêu cầu rút {NguoiDung.DinhDangTienTe(model.SoTien)} về {loai} ({soTaiKhoan}) đang chờ Quản trị viên xử lý.",
            TrangThai = false,
            LienKet = "/user/manage/Index"
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = $"Đã tạo yêu cầu rút {NguoiDung.DinhDangTienTe(model.SoTien)} thành công! Số dư khả dụng còn lại: {vi.DinhDangSoDu()}.",
            soDuMoi = vi.SoDu,
            soDuFormatted = vi.DinhDangSoDu(),
            thoiGian = now.ToString("dd/MM/yyyy HH:mm")
        });
    }
}
