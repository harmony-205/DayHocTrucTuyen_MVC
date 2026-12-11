using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/room")]
public class RoomController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public RoomController(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    // ==================== 1. QUẢN LÝ LỚP HỌC TOÀN HỆ THỐNG (courses.manage) ====================

    [RequirePermission(PermissionCodes.CoursesManage)]
    [HttpGet("")]
    [HttpGet("List")]
    public async Task<IActionResult> List()
    {
        var vm = new AdminRoomListPageVM
        {
            TongLopHoc = await _context.LopHocs.CountAsync(),
            DangHoatDong = await _context.LopHocs.CountAsync(l => l.TrangThai),
            BiKhoa = await _context.LopHocs.CountAsync(l => !l.TrangThai),
            TongHocVienGhiDanh = await _context.HocSinhThuocLops.CountAsync()
        };

        ViewData["PageTitle"] = "QUẢN LÝ LỚP HỌC";
        return View("List", vm);
    }

    [RequirePermission(PermissionCodes.CoursesManage)]
    [HttpGet("getList")]
    public async Task<IActionResult> GetList(
        string? search = null,
        string? status = null,
        string? sort = "ngayTao",
        string? order = "desc",
        int offset = 0,
        int limit = 10)
    {
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.LopHocs
            .AsNoTracking()
            .Include(l => l.MaNdNavigation)
            .Include(l => l.HocSinhThuocLops)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToLowerInvariant();
            if (st is "active" or "true" or "1")
                query = query.Where(l => l.TrangThai);
            else if (st is "locked" or "false" or "0")
                query = query.Where(l => !l.TrangThai);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(l =>
                l.MaLop.ToLower().Contains(kw)
                || l.TenLop.ToLower().Contains(kw)
                || (l.BiDanh != null && l.BiDanh.ToLower().Contains(kw))
                || l.MaNdNavigation.Ten.ToLower().Contains(kw)
                || (l.MaNdNavigation.HoLot != null && l.MaNdNavigation.HoLot.ToLower().Contains(kw)));
        }

        var total = await query.CountAsync();
        var isAsc = string.Equals(order, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "malop" => isAsc ? query.OrderBy(l => l.MaLop) : query.OrderByDescending(l => l.MaLop),
            "tenlop" => isAsc ? query.OrderBy(l => l.TenLop) : query.OrderByDescending(l => l.TenLop),
            "giatien" => isAsc ? query.OrderBy(l => l.GiaTien) : query.OrderByDescending(l => l.GiaTien),
            "trangthai" => isAsc ? query.OrderBy(l => l.TrangThai) : query.OrderByDescending(l => l.TrangThai),
            _ => isAsc ? query.OrderBy(l => l.NgayTao) : query.OrderByDescending(l => l.NgayTao)
        };

        var items = await query.Skip(offset).Take(limit).ToListAsync();

        var rows = items.Select(l => new
        {
            maLop = l.MaLop,
            tenLop = l.TenLop,
            biDanh = l.BiDanh ?? l.MaLop,
            maGv = l.MaNd,
            giaoVien = l.MaNdNavigation.HoTen,
            giaTien = l.GiaTien,
            giaTienFormatted = l.GiaTien <= 0 ? "Miễn phí" : NguoiDung.DinhDangTienTe(l.GiaTien),
            soThanhVien = l.HocSinhThuocLops.Count,
            ngayTao = l.NgayTao.ToString("dd/MM/yyyy"),
            trangThai = l.TrangThai,
            trangThaiText = l.TrangThai ? "Hoạt động" : "Bị khóa"
        }).ToList();

        return Json(new { total, rows });
    }

    [RequirePermission(PermissionCodes.CoursesManage)]
    [HttpPost("LockRoom")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LockRoom([FromForm] LockRoomRequestVM model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.MaLop))
            return BadRequest(new { success = false, message = "Thiếu mã lớp học cần khóa/mở khóa." });

        var targetId = model.MaLop.Trim();
        var lop = await _context.LopHocs.FirstOrDefaultAsync(l => l.MaLop == targetId);
        if (lop == null)
            return NotFound(new { success = false, message = "Không tìm thấy lớp học." });

        var newStatus = model.TrangThai ?? !lop.TrangThai;
        lop.TrangThai = newStatus;

        var now = DateTime.Now;
        var maTb = await _context.SinhMaThongBaoMoiAsync();
        var reasonText = string.IsNullOrWhiteSpace(model.LyDo) ? string.Empty : $" Lý do: {model.LyDo.Trim()}";

        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = lop.MaNd,
            ThoiGian = now,
            LoaiTb = "ADMIN",
            TieuDe = newStatus ? $"Lớp học \"{lop.TenLop}\" đã được mở khóa" : $"Lớp học \"{lop.TenLop}\" đã bị tạm khóa",
            NoiDung = newStatus
                ? $"Quản trị viên đã mở lại hoạt động cho lớp {lop.TenLop} ({lop.MaLop}).{reasonText}"
                : $"Quản trị viên đã tạm khóa lớp {lop.TenLop} ({lop.MaLop}).{reasonText}",
            TrangThai = false,
            LienKet = $"/courses/room/detail/{lop.BiDanh ?? lop.MaLop}"
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            maLop = lop.MaLop,
            trangThai = lop.TrangThai,
            trangThaiText = lop.TrangThai ? "Hoạt động" : "Bị khóa",
            message = lop.TrangThai
                ? $"Đã mở khóa lớp học {lop.TenLop} ({lop.MaLop})."
                : $"Đã khóa lớp học {lop.TenLop} ({lop.MaLop})."
        });
    }

    // ==================== 2. XỬ LÝ BÁO CÁO VI PHẠM & GỬI THÔNG BÁO (reports.manage) ====================

    [RequirePermission(PermissionCodes.ReportsManage)]
    [HttpGet("Report")]
    public async Task<IActionResult> Report()
    {
        var weekAgo = DateTime.Now.AddDays(-7);
        var vm = new AdminReportPageVM
        {
            TongBaoCao = await _context.BaoCaos.CountAsync(),
            BaoCaoTuanNay = await _context.BaoCaos.CountAsync(b => b.ThoiGian >= weekAgo)
        };

        ViewData["PageTitle"] = "PHẢN HỒI - BÁO CÁO";
        return View("Report", vm);
    }

    [RequirePermission(PermissionCodes.ReportsManage)]
    [HttpGet("getReport")]
    public async Task<IActionResult> GetReport(
        string? search = null,
        string? sort = "thoiGian",
        string? order = "desc",
        int offset = 0,
        int limit = 10)
    {
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.BaoCaos
            .AsNoTracking()
            .Include(b => b.MaNdNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(b =>
                b.MaBaoCao.ToLower().Contains(kw)
                || b.MaNd.ToLower().Contains(kw)
                || b.ChiMuc.ToLower().Contains(kw)
                || b.NoiDung.ToLower().Contains(kw)
                || (b.GhiChu != null && b.GhiChu.ToLower().Contains(kw))
                || b.MaNdNavigation.Ten.ToLower().Contains(kw)
                || (b.MaNdNavigation.HoLot != null && b.MaNdNavigation.HoLot.ToLower().Contains(kw)));
        }

        var total = await query.CountAsync();
        var isAsc = string.Equals(order, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "mabaocao" => isAsc ? query.OrderBy(b => b.MaBaoCao) : query.OrderByDescending(b => b.MaBaoCao),
            "chimuc" => isAsc ? query.OrderBy(b => b.ChiMuc) : query.OrderByDescending(b => b.ChiMuc),
            _ => isAsc ? query.OrderBy(b => b.ThoiGian) : query.OrderByDescending(b => b.ThoiGian)
        };

        var items = await query.Skip(offset).Take(limit).ToListAsync();

        var rows = items.Select(b => new
        {
            maBaoCao = b.MaBaoCao,
            maNd = b.MaNd,
            nguoiGui = b.MaNdNavigation.HoTen,
            email = b.MaNdNavigation.Email,
            thoiGian = b.ThoiGian.ToString("dd/MM/yyyy HH:mm"),
            chiMuc = b.ChiMuc,
            noiDung = b.NoiDung,
            ghiChu = b.GhiChu ?? string.Empty
        }).ToList();

        return Json(new { total, rows });
    }

    [RequirePermission(PermissionCodes.ReportsManage)]
    [HttpPost("sendNoti")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendNoti([FromForm] AdminSendNotiVM model)
    {
        if (!ModelState.IsValid)
        {
            var err = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                ?? "Vui lòng nhập đầy đủ thông tin thông báo.";
            return BadRequest(new { success = false, message = err });
        }

        var targetId = model.MaNd.Trim();
        var userExists = await _context.NguoiDungs.AnyAsync(u => u.MaNd == targetId);
        if (!userExists)
            return NotFound(new { success = false, message = "Không tìm thấy người dùng nhận thông báo." });

        var now = DateTime.Now;
        var maTb = await _context.SinhMaThongBaoMoiAsync();
        while (await _context.ThongBaos.AnyAsync(t => t.MaTb == maTb && t.MaNd == targetId && t.ThoiGian == now))
        {
            now = now.AddMilliseconds(1);
        }

        var lienKet = string.IsNullOrWhiteSpace(model.LienKet)
            ? "/user/notification/Detail"
            : model.LienKet.Trim();

        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = targetId,
            ThoiGian = now,
            LoaiTb = "ADMIN",
            TieuDe = model.TieuDe.Trim(),
            NoiDung = model.NoiDung.Trim(),
            TrangThai = false,
            LienKet = lienKet
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            maTb,
            message = $"Đã gửi thông báo tới người dùng {targetId} thành công!"
        });
    }

    [RequirePermission(PermissionCodes.ReportsManage)]
    [HttpPost("removeReport")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveReport([FromForm] RemoveReportRequestVM model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.MaBaoCao))
            return BadRequest(new { success = false, message = "Thiếu mã báo cáo cần xóa." });

        var reportId = model.MaBaoCao.Trim();
        var report = await _context.BaoCaos.FirstOrDefaultAsync(b => b.MaBaoCao == reportId);
        if (report == null)
            return NotFound(new { success = false, message = "Không tìm thấy báo cáo vi phạm." });

        _context.BaoCaos.Remove(report);
        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            maBaoCao = reportId,
            message = $"Đã xóa báo cáo vi phạm {reportId}."
        });
    }
}
