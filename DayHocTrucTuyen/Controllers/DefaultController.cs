using System.Diagnostics;
using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Public;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Controllers;

public class DefaultController : Controller
{
    public const string WelcomeGiftNote = "Nhận tiền từ quà tặng.";

    private readonly DayHocTrucTuyenContext _context;
    private readonly IEmailService _emailService;

    public DefaultController(DayHocTrucTuyenContext context, IEmailService emailService)
    {
        _context = context;
        _emailService = emailService;
    }

    private async Task<PublicStatsVM> LoadStatsAsync()
    {
        return new PublicStatsVM
        {
            TongKhoaHoc = await _context.LopHocs.CountAsync(),
            TongThanhVien = await _context.NguoiDungs.CountAsync(),
            TongGiaoVien = await _context.NguoiDungs.CountAsync(u => u.MaLoai == RoleCodes.GiaoVien),
            TongHocSinh = await _context.NguoiDungs.CountAsync(u => u.MaLoai == RoleCodes.HocSinh)
        };
    }

    private async Task<List<PublicCourseCardVM>> QueryRecommendedCoursesAsync(string? keyword, string? tagFilter, string? currentUserId)
    {
        var preferredTagIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            var recentRoomIds = await _context.LichSuTruyCaps
                .AsNoTracking()
                .Where(x => x.MaNd == currentUserId)
                .OrderByDescending(x => x.ThoiGian)
                .Take(20)
                .Select(x => x.MaLop)
                .Distinct()
                .ToListAsync();

            if (recentRoomIds.Count > 0)
            {
                var tags = await _context.LopThuocTags
                    .AsNoTracking()
                    .Where(lt => recentRoomIds.Contains(lt.MaLop))
                    .Select(lt => lt.MaTag)
                    .Distinct()
                    .ToListAsync();

                foreach (var t in tags) preferredTagIds.Add(t);
            }
        }

        var query = _context.LopHocs
            .AsNoTracking()
            .Where(l => l.TrangThai)
            .Include(l => l.MaNdNavigation)
            .Include(l => l.LopThuocTags)
                .ThenInclude(lt => lt.MaTagNavigation)
            .Include(l => l.HocSinhThuocLops)
            .Include(l => l.LichSuTruyCaps)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(tagFilter))
        {
            var tf = tagFilter.Trim().ToLowerInvariant();
            query = query.Where(l => l.LopThuocTags.Any(lt =>
                lt.MaTag.ToLower() == tf || lt.MaTagNavigation.TenTag.ToLower() == tf));
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            query = query.Where(l =>
                l.TenLop.ToLower().Contains(kw) ||
                l.BiDanh.ToLower().Contains(kw) ||
                (l.MoTa != null && l.MoTa.ToLower().Contains(kw)) ||
                l.MaNdNavigation.Ten.ToLower().Contains(kw) ||
                l.LopThuocTags.Any(lt => lt.MaTagNavigation.TenTag.ToLower().Contains(kw)));
        }

        var rawList = await query.ToListAsync();

        var ranked = rawList
            .OrderByDescending(l =>
            {
                int personalScore = l.LopThuocTags.Count(lt => preferredTagIds.Contains(lt.MaTag)) * 10;
                int popularityScore = l.HocSinhThuocLops.Count * 3 + l.LichSuTruyCaps.Count;
                return personalScore + popularityScore;
            })
            .ThenByDescending(l => l.NgayTao)
            .Select(l => new PublicCourseCardVM
            {
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                BiDanh = l.BiDanh,
                MoTa = string.IsNullOrWhiteSpace(l.MoTa) ? "Lớp chưa có thông tin mô tả !" : l.MoTa,
                GiaTien = l.GiaTien,
                GiaTienFormatted = l.DinhDangGiaTien(),
                LaMienPhi = l.LaMienPhi,
                ImgBia = l.LayUrlAnhBia(),
                MaGiaoVien = l.MaNd,
                TenGiaoVien = l.MaNdNavigation?.Ten ?? "Giáo viên",
                AvatarGiaoVien = l.MaNdNavigation?.LayUrlAvatar() ?? "/images/default-avatar.svg",
                SoThanhVien = l.HocSinhThuocLops.Count,
                SoLuotTruyCap = l.LichSuTruyCaps.Count,
                Tags = l.LopThuocTags.Select(lt => lt.MaTagNavigation.TenTag).Distinct().ToList()
            })
            .ToList();

        return ranked;
    }

    // ==================== MÀN 4: TRANG CHỦ ====================

    [HttpGet("/")]
    [HttpGet("/default")]
    [HttpGet("/default/index")]
    public async Task<IActionResult> Index()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var vm = new HomePageVM
        {
            Stats = await LoadStatsAsync(),
            DanhSachTag = await _context.Tags.AsNoTracking().OrderBy(t => t.MaTag).Take(12).ToListAsync(),
            KhoaHocPhoBien = (await QueryRecommendedCoursesAsync(null, null, currentUserId)).Take(9).ToList()
        };

        return View(vm);
    }

    // ==================== MÀN 5: THÔNG TIN ====================

    [HttpGet("/default/about")]
    [HttpGet("/default/info")]
    public async Task<IActionResult> About()
    {
        var stats = await LoadStatsAsync();
        return View(stats);
    }

    // ==================== MÀN 6: KHÓA HỌC (HTML + JSON AJAX) ====================

    [HttpGet("/default/courses")]
    [HttpPost("/default/courses")]
    public async Task<IActionResult> Courses(string? q = null, string? tag = null, int? offset = null, int? limit = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var allMatched = await QueryRecommendedCoursesAsync(q, tag, currentUserId);

        // Trả về JSON khi có offset và limit (phục vụ AJAX phân trang / tải thêm theo CLAUDE.md mục 5.3)
        if (offset.HasValue && limit.HasValue)
        {
            var safeOffset = Math.Max(0, offset.Value);
            var safeLimit = Math.Clamp(limit.Value, 1, 50);
            var pageItems = allMatched.Skip(safeOffset).Take(safeLimit).ToList();
            return Json(new
            {
                total = allMatched.Count,
                offset = safeOffset,
                limit = safeLimit,
                hasMore = safeOffset + pageItems.Count < allMatched.Count,
                items = pageItems
            });
        }

        const int initialPageSize = 9;
        var allTags = await _context.Tags.AsNoTracking().OrderBy(t => t.MaTag).ToListAsync();
        var selectedTagName = string.IsNullOrWhiteSpace(tag)
            ? null
            : allTags.FirstOrDefault(t =>
                t.MaTag.Equals(tag, StringComparison.OrdinalIgnoreCase) ||
                t.TenTag.Equals(tag, StringComparison.OrdinalIgnoreCase))?.TenTag ?? tag;

        var vm = new CoursesPageVM
        {
            TuKhoa = q,
            MaTag = tag,
            TenTagDangLoc = selectedTagName,
            DanhSachTag = allTags,
            KhoaHoc = allMatched.Take(initialPageSize).ToList(),
            TongSoKhoaHoc = allMatched.Count,
            PageSize = initialPageSize,
            HasMore = allMatched.Count > initialPageSize,
            DaDangNhap = User.Identity?.IsAuthenticated == true
        };

        return View(vm);
    }

    // ==================== MÀN 7: SỰ KIỆN & QUÀ TẶNG THÀNH VIÊN MỚI ====================

    [HttpGet("/default/events")]
    public async Task<IActionResult> Events()
    {
        var vm = new EventsPageVM
        {
            DaDangNhap = User.Identity?.IsAuthenticated == true
        };

        if (vm.DaDangNhap)
        {
            var maNd = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var giftLog = await _context.LichSuGiaoDichs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.MaNd == maNd && x.GhiChu == WelcomeGiftNote);

            if (giftLog != null)
            {
                vm.DaNhanQuaChaoMung = true;
                vm.SoTienDaNhanFormatted = NguoiDung.DinhDangTienTe(giftLog.SoTien);
            }
        }

        return View(vm);
    }

    [Authorize]
    [HttpPost("/default/claimWelcomeGift")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClaimWelcomeGift()
    {
        var maNd = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maNd))
            return Json(new { success = false, message = "Vui lòng đăng nhập để nhận thưởng." });

        var alreadyClaimed = await _context.LichSuGiaoDichs
            .AnyAsync(x => x.MaNd == maNd && x.GhiChu == WelcomeGiftNote);

        if (alreadyClaimed)
        {
            return Json(new
            {
                success = false,
                alreadyClaimed = true,
                message = "Bạn đã nhận phần thưởng chào mừng thành viên mới trước đó rồi!"
            });
        }

        var vi = await _context.ViNguoiDungs.FirstOrDefaultAsync(v => v.MaNd == maNd);
        if (vi == null)
        {
            vi = new ViNguoiDung { MaNd = maNd, SoDu = 0m, NgayMo = DateTime.Now, TrangThai = true };
            _context.ViNguoiDungs.Add(vi);
        }

        // Thưởng ngẫu nhiên 100.000 VNĐ – 200.000 VNĐ (bội số 1.000 VNĐ)
        decimal rewardAmount = Random.Shared.Next(100, 201) * 1_000m;
        var now = DateTime.Now;
        var history = vi.CongTien(rewardAmount, WelcomeGiftNote, now);
        _context.LichSuGiaoDichs.Add(history);

        var maTb = await _context.SinhMaThongBaoMoiAsync();
        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = maNd,
            ThoiGian = now,
            LoaiTb = "GIFT",
            TieuDe = "Quà tặng chào mừng thành viên mới",
            NoiDung = $"Bạn vừa nhận được {NguoiDung.DinhDangTienTe(rewardAmount)} vào ví tài khoản.",
            TrangThai = false,
            LienKet = "/user/manage/Index"
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            amount = rewardAmount,
            amountFormatted = NguoiDung.DinhDangTienTe(rewardAmount),
            newBalanceFormatted = vi.DinhDangSoDu(),
            message = $"Chúc mừng! Bạn vừa nhận được {NguoiDung.DinhDangTienTe(rewardAmount)} vào ví tài khoản."
        });
    }

    // ==================== MÀN 8: LIÊN HỆ ====================

    [HttpGet("/default/contact")]
    public IActionResult Contact()
    {
        var vm = new ContactFormVM();
        if (User.Identity?.IsAuthenticated == true)
        {
            vm.HoTen = User.FindFirstValue(ClaimTypes.GivenName) ?? User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
            vm.Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        }
        return View(vm);
    }

    [HttpPost("/default/contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactFormVM model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var html = $@"
            <h4>Phản hồi mới từ trang Liên hệ - Dạy Học Trực Tuyến</h4>
            <p><strong>Người gửi:</strong> {model.HoTen} ({model.Email})</p>
            <p><strong>Tiêu đề:</strong> {model.TieuDe}</p>
            <p><strong>Nội dung:</strong><br/>{model.NoiDung}</p>";

        await _emailService.SendHtmlEmailAsync("duongvietkp2005@gmail.com", $"[Liên hệ] {model.TieuDe}", html);

        ViewData["ContactSuccess"] = "Cảm ơn bạn đã liên hệ! Chúng tôi đã ghi nhận ý kiến của bạn và sẽ phản hồi trong thời gian sớm nhất.";
        ModelState.Clear();
        return View(new ContactFormVM());
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
