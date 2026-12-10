using System.Globalization;
using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;
using DayHocTrucTuyen.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.User.Controllers;

[Area("User")]
[Authorize]
[Route("user/manage")]
public class ManageController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public ManageController(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.ViNguoiDung)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound();

        var tenVaiTro = !string.IsNullOrWhiteSpace(user.MaLoaiNavigation?.TenLoai)
            ? user.MaLoaiNavigation.TenLoai
            : user.MaLoai switch
            {
                RoleCodes.Admin => "Quản trị viên",
                RoleCodes.GiaoVien => "Giáo viên",
                _ => "Học sinh"
            };

        var soDu = user.ViNguoiDung?.SoDu ?? 0m;
        var soDuFormatted = NguoiDung.DinhDangTienTe(soDu);
        var weekAgo = DateTime.Now.AddDays(-7);

        var stats = new ProfileStatsWidgetVM
        {
            MaNd = currentUserId,
            TongLuotThich = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == currentUserId),
            LuotThichTuanNay = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == currentUserId && t.ThoiGian >= weekAgo),
            TongLuotGheTham = await _context.XemTrangs.CountAsync(x => x.NguoiDung == currentUserId),
            LuotGheThamTuanNay = await _context.XemTrangs.CountAsync(x => x.NguoiDung == currentUserId && x.ThoiGian >= weekAgo)
        };

        var yearsInDb = await _context.LichSuGiaoDichs
            .AsNoTracking()
            .Where(x => x.MaNd == currentUserId)
            .Select(x => x.ThoiGian.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToListAsync();

        var currentYear = DateTime.Now.Year;
        if (!yearsInDb.Contains(currentYear))
            yearsInDb.Insert(0, currentYear);

        var recentWithdrawals = await _context.YeuCauThanhToans
            .AsNoTracking()
            .Where(y => y.MaNd == currentUserId)
            .OrderByDescending(y => y.ThoiGian)
            .Take(5)
            .ToListAsync();

        var vm = new UserManageIndexVM
        {
            NguoiDung = user,
            Header = new ProfileHeaderVM
            {
                NguoiDung = user,
                TenVaiTro = tenVaiTro,
                SoDuViFormatted = soDuFormatted,
                ShowWalletControls = true,
                ShowEditMediaControls = false,
                IsOwnProfile = true,
                DaYeuThich = false
            },
            Stats = stats,
            SoDuVi = soDu,
            SoDuViFormatted = soDuFormatted,
            NamHienTai = currentYear,
            DanhSachNam = yearsInDb,
            YeuCauRutTienGanDay = recentWithdrawals
        };

        ViewData["PageTitle"] = "Trung tâm cá nhân";
        return View("Index", vm);
    }

    /// <summary>
    /// API dữ liệu bảng lịch sử giao dịch cho Bootstrap Table (tìm kiếm, sắp xếp, phân trang; lọc RLS theo currentUserId).
    /// </summary>
    [HttpGet("getTransHisTable")]
    public async Task<IActionResult> GetTransHisTable(
        string? search = null,
        string? sort = "thoiGian",
        string? order = "desc",
        int offset = 0,
        int limit = 10)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.LichSuGiaoDichs
            .AsNoTracking()
            .Where(x => x.MaNd == currentUserId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.GhiChu != null && x.GhiChu.ToLower().Contains(kw));
        }

        var total = await query.CountAsync();
        var isAsc = string.Equals(order, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "sotien" => isAsc ? query.OrderBy(x => x.SoTien) : query.OrderByDescending(x => x.SoTien),
            "sodu" => isAsc ? query.OrderBy(x => x.SoDu) : query.OrderByDescending(x => x.SoDu),
            "ghichu" => isAsc ? query.OrderBy(x => x.GhiChu) : query.OrderByDescending(x => x.GhiChu),
            _ => isAsc ? query.OrderBy(x => x.ThoiGian) : query.OrderByDescending(x => x.ThoiGian)
        };

        var items = await query
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        var viCulture = new CultureInfo("vi-VN");
        var rows = items.Select(x => new
        {
            thoiGian = x.ThoiGian.ToString("dd/MM/yyyy h:mm tt", viCulture),
            thoiGianIso = x.ThoiGian.ToString("O"),
            thuVao = x.ThuVao,
            soTien = x.SoTien,
            soTienFormatted = (x.ThuVao ? "+" : "-") + NguoiDung.DinhDangTienTe(x.SoTien),
            soDu = x.SoDu,
            soDuFormatted = NguoiDung.DinhDangTienTe(x.SoDu),
            ghiChu = x.GhiChu ?? string.Empty
        }).ToList();

        return Json(new { total, rows });
    }

    /// <summary>
    /// API dữ liệu thống kê tổng thu / tổng chi theo 12 tháng trong năm cho biểu đồ ECharts (lọc RLS theo currentUserId).
    /// </summary>
    [HttpGet("getTransHisOfYear")]
    public async Task<IActionResult> GetTransHisOfYear(int? year = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var targetYear = year ?? DateTime.Now.Year;
        if (targetYear < 2000 || targetYear > 2100)
            targetYear = DateTime.Now.Year;

        var transactions = await _context.LichSuGiaoDichs
            .AsNoTracking()
            .Where(x => x.MaNd == currentUserId && x.ThoiGian.Year == targetYear)
            .Select(x => new { x.ThoiGian.Month, x.ThuVao, x.SoTien })
            .ToListAsync();

        var thuVao = new decimal[12];
        var chiRa = new decimal[12];

        foreach (var tx in transactions)
        {
            var idx = tx.Month - 1;
            if (idx < 0 || idx >= 12) continue;

            if (tx.ThuVao)
                thuVao[idx] += tx.SoTien;
            else
                chiRa[idx] += tx.SoTien;
        }

        var labels = Enumerable.Range(1, 12).Select(m => $"Tháng {m}").ToArray();

        return Json(new
        {
            year = targetYear,
            labels,
            thuVao,
            chiRa,
            tongThu = thuVao.Sum(),
            tongChi = chiRa.Sum(),
            tongThuFormatted = NguoiDung.DinhDangTienTe(thuVao.Sum()),
            tongChiFormatted = NguoiDung.DinhDangTienTe(chiRa.Sum())
        });
    }
}
