using System.Security.Claims;
using System.Text.RegularExpressions;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Courses;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.Courses.Controllers;

[Area("Courses")]
[Authorize]
public class RoomController : Controller
{
    private readonly DayHocTrucTuyenContext _context;
    private readonly IPermissionService _permissionService;
    private readonly IWebHostEnvironment _env;

    public RoomController(
        DayHocTrucTuyenContext context,
        IPermissionService permissionService,
        IWebHostEnvironment env)
    {
        _context = context;
        _permissionService = permissionService;
        _env = env;
    }

    private string? GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAjaxRequest()
    {
        if (Request?.Headers == null)
            return false;

        return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers.Accept.Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase));
    }

    private async Task<NguoiDung?> LoadCurrentUserAsync(string maNd)
    {
        return await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.ViNguoiDung)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == maNd);
    }

    private async Task<LopHoc?> FindCourseByIdOrAliasAsync(string id, bool asNoTracking = false)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var key = id.Trim();
        var query = _context.LopHocs
            .Include(l => l.MaNdNavigation)
                .ThenInclude(u => u.TrangThaiNangCap)
                    .ThenInclude(t => t!.MaGoiNavigation)
            .Include(l => l.LopThuocTags)
                .ThenInclude(lt => lt.MaTagNavigation)
            .Include(l => l.HocSinhThuocLops)
                .ThenInclude(h => h.MaNdNavigation)
            .Include(l => l.DanhGiaLops)
            .AsQueryable();

        if (asNoTracking)
            query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(l => l.MaLop == key || l.BiDanh == key);
    }

    private async Task<List<SuggestedCourseItemVM>> LoadSuggestedCoursesAsync(string currentUserId, string? excludeMaLop = null)
    {
        var preferredTagIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
            var tagIds = await _context.LopThuocTags
                .AsNoTracking()
                .Where(lt => recentRoomIds.Contains(lt.MaLop))
                .Select(lt => lt.MaTag)
                .Distinct()
                .ToListAsync();

            foreach (var t in tagIds)
                preferredTagIds.Add(t);
        }

        var joinedIds = await _context.HocSinhThuocLops
            .AsNoTracking()
            .Where(h => h.MaNd == currentUserId)
            .Select(h => h.MaLop)
            .ToListAsync();
        var joinedSet = new HashSet<string>(joinedIds, StringComparer.OrdinalIgnoreCase);

        var candidates = await _context.LopHocs
            .AsNoTracking()
            .Where(l => l.TrangThai && l.MaNd != currentUserId && (excludeMaLop == null || l.MaLop != excludeMaLop))
            .Include(l => l.MaNdNavigation)
            .Include(l => l.LopThuocTags)
                .ThenInclude(lt => lt.MaTagNavigation)
            .Include(l => l.HocSinhThuocLops)
            .Include(l => l.LichSuTruyCaps)
            .ToListAsync();

        return candidates
            .Where(l => !joinedSet.Contains(l.MaLop))
            .OrderByDescending(l =>
            {
                int tagScore = l.LopThuocTags.Count(lt => preferredTagIds.Contains(lt.MaTag)) * 10;
                int popScore = l.HocSinhThuocLops.Count * 3 + l.LichSuTruyCaps.Count;
                return tagScore + popScore;
            })
            .ThenByDescending(l => l.NgayTao)
            .Take(8)
            .Select(l => new SuggestedCourseItemVM
            {
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                BiDanh = l.BiDanh,
                ImgBia = l.LayUrlAnhBia(),
                GiaTienFormatted = l.DinhDangGiaTien(),
                LaMienPhi = l.LaMienPhi,
                TenGiaoVienNgan = l.MaNdNavigation?.Ten ?? "Giáo viên",
                AvatarGiaoVien = l.MaNdNavigation?.LayUrlAvatar() ?? "/images/default-avatar.svg",
                Tags = l.LopThuocTags.Select(lt => lt.MaTagNavigation.TenTag).Distinct().Take(2).ToList()
            })
            .ToList();
    }

    // ==================== MÀN 15: DANH SÁCH LỚP HỌC (CLASSROOM) ====================

    [HttpGet("/courses/room")]
    [HttpGet("/courses/room/index")]
    [HttpGet("/courses/room/list")]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> Index(string? q = null, int ownLimit = 4, int joinedLimit = 4)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        ownLimit = Math.Clamp(ownLimit, 1, 100);
        joinedLimit = Math.Clamp(joinedLimit, 1, 100);

        var coQuyenTaoLop = await _permissionService.UserHasPermissionAsync(maNd, PermissionCodes.CoursesCreate);
        var kw = q?.Trim().ToLowerInvariant();

        // 1. Khu vực "Lớp của bạn" (Lớp do người dùng hiện tại làm chủ lớp)
        var ownCoursesRaw = await _context.LopHocs
            .AsNoTracking()
            .Where(l => l.MaNd == maNd)
            .Include(l => l.MaNdNavigation)
                .ThenInclude(u => u.TrangThaiNangCap)
                    .ThenInclude(t => t!.MaGoiNavigation)
            .Include(l => l.LopThuocTags)
                .ThenInclude(lt => lt.MaTagNavigation)
            .Include(l => l.HocSinhThuocLops)
            .Include(l => l.BaiDangs)
                .ThenInclude(b => b.CamXucs)
            .OrderByDescending(l => l.NgayTao)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(kw))
        {
            ownCoursesRaw = ownCoursesRaw.Where(l =>
                l.TenLop.ToLowerInvariant().Contains(kw) ||
                l.BiDanh.ToLowerInvariant().Contains(kw) ||
                (l.MoTa != null && l.MoTa.ToLowerInvariant().Contains(kw)) ||
                l.LopThuocTags.Any(lt => lt.MaTagNavigation.TenTag.ToLowerInvariant().Contains(kw))).ToList();
        }

        var ownMapped = ownCoursesRaw.Select(l => MapToClassroomItem(l, maNd, l.NgayTao)).ToList();

        // 2. Khu vực "Lớp bạn đã tham gia" (HocSinhThuocLop) — truy vấn qua LopHocs để tránh vòng lặp Include
        var joinedEnrollments = await _context.HocSinhThuocLops
            .AsNoTracking()
            .Where(h => h.MaNd == maNd && h.MaLopNavigation.MaNd != maNd)
            .Select(h => new { h.MaLop, h.NgayThamGia })
            .ToListAsync();

        var joinedDateByLop = joinedEnrollments
            .GroupBy(x => x.MaLop, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Max(x => x.NgayThamGia), StringComparer.OrdinalIgnoreCase);

        var joinedCourseIds = joinedDateByLop.Keys.ToList();

        var joinedCoursesRaw = joinedCourseIds.Count == 0
            ? new List<LopHoc>()
            : await _context.LopHocs
                .AsNoTrackingWithIdentityResolution()
                .Where(l => joinedCourseIds.Contains(l.MaLop))
                .Include(l => l.MaNdNavigation)
                    .ThenInclude(u => u.TrangThaiNangCap)
                        .ThenInclude(t => t!.MaGoiNavigation)
                .Include(l => l.LopThuocTags)
                    .ThenInclude(lt => lt.MaTagNavigation)
                .Include(l => l.HocSinhThuocLops)
                .Include(l => l.BaiDangs)
                    .ThenInclude(b => b.CamXucs)
                .ToListAsync();

        if (!string.IsNullOrWhiteSpace(kw))
        {
            joinedCoursesRaw = joinedCoursesRaw.Where(l =>
                l.TenLop.ToLowerInvariant().Contains(kw) ||
                l.BiDanh.ToLowerInvariant().Contains(kw) ||
                (l.MoTa != null && l.MoTa.ToLowerInvariant().Contains(kw)) ||
                l.MaNdNavigation.HoTen.ToLowerInvariant().Contains(kw) ||
                l.LopThuocTags.Any(lt => lt.MaTagNavigation.TenTag.ToLowerInvariant().Contains(kw))).ToList();
        }

        var joinedMapped = joinedCoursesRaw
            .OrderByDescending(l => joinedDateByLop.GetValueOrDefault(l.MaLop, l.NgayTao))
            .Select(l => MapToClassroomItem(l, maNd, joinedDateByLop.GetValueOrDefault(l.MaLop, l.NgayTao)))
            .ToList();

        // 3. Thống kê Sidebar phải cho Màn 15
        var overviewSidebar = new ClassroomOverviewSidebarVM
        {
            TongLopThamGia = await _context.HocSinhThuocLops.CountAsync(x => x.MaNd == maNd)
                             + await _context.LopHocs.CountAsync(x => x.MaNd == maNd),
            TongBaiDang = await _context.BaiDangs.CountAsync(x => x.MaNd == maNd),
            TongBinhLuan = await _context.BinhLuans.CountAsync(x => x.MaNd == maNd),
            TongCamXuc = await _context.CamXucs.CountAsync(x => x.MaNd == maNd),
            HoatDongGanDay = await _context.ThongBaos
                .AsNoTracking()
                .Where(t => t.MaNd == maNd)
                .OrderByDescending(t => t.ThoiGian)
                .Take(4)
                .ToListAsync()
        };

        var vm = new ClassroomIndexVM
        {
            TuKhoa = q,
            CoQuyenTaoLop = coQuyenTaoLop,
            GioiHanUploadMb = currentUser.LayGioiHanUploadMb(),
            TongLopCuaBan = ownMapped.Count,
            LopCuaBan = ownMapped.Take(ownLimit).ToList(),
            TongLopDaThamGia = joinedMapped.Count,
            LopDaThamGia = joinedMapped.Take(joinedLimit).ToList(),
            DanhSachTag = await _context.Tags.AsNoTracking().OrderBy(t => t.MaTag).ToListAsync(),
            OverviewSidebar = overviewSidebar
        };

        return View(vm);
    }

    private static ClassroomCourseItemVM MapToClassroomItem(LopHoc l, string currentUserId, DateTime ngayHienThi)
    {
        var laChuLop = string.Equals(l.MaNd, currentUserId, StringComparison.OrdinalIgnoreCase);
        return new ClassroomCourseItemVM
        {
            MaLop = l.MaLop,
            TenLop = l.TenLop,
            BiDanh = l.BiDanh,
            MoTa = string.IsNullOrWhiteSpace(l.MoTa) ? "Lớp chưa có thông tin mô tả !" : l.MoTa,
            ImgBia = l.LayUrlAnhBia(),
            GiaTienFormatted = l.DinhDangGiaTien(),
            LaMienPhi = l.LaMienPhi,
            TrangThai = l.TrangThai,
            MaGiaoVien = l.MaNd,
            TenGiaoVien = l.MaNdNavigation?.HoTen ?? "Giáo viên",
            AvatarGiaoVien = l.MaNdNavigation?.LayUrlAvatar() ?? "/images/default-avatar.svg",
            AvatarFrameGiaoVien = l.MaNdNavigation?.LayKhungAvatarCssClass() ?? string.Empty,
            LaChuLop = laChuLop,
            VaiTroNhan = laChuLop ? "là giáo viên" : "là thành viên",
            NgayHienThi = ngayHienThi,
            SoThanhVien = l.HocSinhThuocLops.Count,
            SoBaiDang = l.BaiDangs.Count,
            SoCamXuc = l.BaiDangs.Sum(b => b.CamXucs.Count),
            Tags = l.LopThuocTags.Select(lt => lt.MaTagNavigation.TenTag).Distinct().ToList()
        };
    }

    // ==================== TẠO LỚP HỌC MỚI (RBAC POLICY: courses.create) ====================

    [HttpPost("/courses/room/createRoom")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesCreate)]
    public async Task<IActionResult> CreateRoom([FromForm] CreateRoomInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        if (string.IsNullOrWhiteSpace(input.TenLop))
            return ReturnError("Vui lòng nhập tên lớp học.", "/courses/room");

        if (input.GiaTien < 0)
            return ReturnError("Học phí lớp học không hợp lệ.", "/courses/room");

        string biDanh;
        if (string.IsNullOrWhiteSpace(input.BiDanh))
        {
            do
            {
                biDanh = LopHoc.SinhBiDanhNgauNhien();
            } while (await _context.LopHocs.AnyAsync(l => l.BiDanh == biDanh));
        }
        else
        {
            biDanh = input.BiDanh.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(biDanh, @"^[a-z0-9\-_]+$"))
                return ReturnError("Bí danh chỉ được chứa chữ cái không dấu, chữ số, dấu gạch ngang hoặc gạch dưới.", "/courses/room");

            if (await _context.LopHocs.AnyAsync(l => l.BiDanh == biDanh))
                return ReturnError($"Bí danh '{biDanh}' đã được sử dụng bởi lớp học khác.", "/courses/room");
        }

        string? imgBiaPath = null;
        if (input.ImgBiaFile != null && input.ImgBiaFile.Length > 0)
        {
            var upload = await CourseUploadHelper.SaveCoverImageAsync(
                input.ImgBiaFile,
                currentUser.LayGioiHanUploadMb(),
                _env);

            if (!upload.Ok)
                return ReturnError(upload.Error ?? "Không thể tải lên ảnh bìa.", "/courses/room");

            imgBiaPath = upload.VirtualPath;
        }

        var maLop = await _context.SinhMaLopMoiAsync();
        var newCourse = new LopHoc
        {
            MaLop = maLop,
            MaNd = maNd,
            NgayTao = DateTime.Now,
            TenLop = input.TenLop.Trim(),
            BiDanh = biDanh,
            GiaTien = Math.Round(input.GiaTien, 0, MidpointRounding.AwayFromZero),
            MoTa = string.IsNullOrWhiteSpace(input.MoTa) ? null : input.MoTa.Trim(),
            TrangThai = true,
            ImgBia = imgBiaPath
        };

        _context.LopHocs.Add(newCourse);

        if (input.TagIds != null && input.TagIds.Count > 0)
        {
            var requestedTags = input.TagIds
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var validTagIds = await _context.Tags
                .AsNoTracking()
                .Where(t => requestedTags.Contains(t.MaTag))
                .Select(t => t.MaTag)
                .ToListAsync();

            foreach (var tagId in validTagIds)
            {
                _context.LopThuocTags.Add(new LopThuocTag
                {
                    MaLop = maLop,
                    MaTag = tagId
                });
            }
        }

        await _context.SaveChangesAsync();

        var redirectUrl = $"/courses/room/detail/{biDanh}";
        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maLop,
                biDanh,
                redirectUrl,
                message = "Đã tạo lớp học mới thành công!"
            });
        }

        TempData["SuccessMessage"] = "Đã tạo lớp học mới thành công!";
        return Redirect(redirectUrl);
    }

    // ==================== MÀN 16 & MÀN 17: CHI TIẾT LỚP HỌC ====================

    [HttpGet("/courses/room/detail/{id}")]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> Detail(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(id, asNoTracking: true);
        if (lop == null)
            return NotFound();

        // Ghi vết lịch sử truy cập phục vụ cá nhân hóa gợi ý "Dành cho bạn"
        _context.LichSuTruyCaps.Add(new LichSuTruyCap
        {
            ThoiGian = DateTime.UtcNow,
            MaNd = maNd,
            MaLop = lop.MaLop
        });
        await _context.SaveChangesAsync();

        var laChuLop = string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
        var laAdmin = currentUser.LaAdmin;
        var laHocVien = lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, maNd, StringComparison.OrdinalIgnoreCase));

        var myRating = lop.DanhGiaLops.FirstOrDefault(d => string.Equals(d.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
        var soDuVi = currentUser.ViNguoiDung?.SoDu ?? 0m;
        var suggested = await LoadSuggestedCoursesAsync(maNd, lop.MaLop);

        var vm = new RoomDetailVM
        {
            LopHoc = lop,
            NguoiDungHienTai = currentUser,
            LaChuLop = laChuLop,
            LaAdmin = laAdmin,
            LaHocVien = laHocVien,
            SoDuViHienTai = soDuVi,
            SoDuViFormatted = NguoiDung.DinhDangTienTe(soDuVi),
            GioiHanUploadMb = currentUser.LayGioiHanUploadMb(),
            DiemDanhGiaTrungBinh = lop.TinhDiemDanhGiaTrungBinh(),
            TongSoDanhGia = lop.DanhGiaLops.Count,
            DiemDanhGiaCuaToi = myRating?.MucDo,
            NhanXetDanhGiaCuaToi = myRating?.GhiChu,
            Tags = lop.LopThuocTags.Select(lt => lt.MaTagNavigation.TenTag).Distinct().ToList(),
            KhoaHocGoiY = suggested
        };

        // Màn 16: Chưa phải thành viên lớp (và không phải Chủ lớp / Admin)
        if (!vm.CoQuyenXemNoiDung)
        {
            return View("DetailGuest", vm);
        }

        // Màn 17: Đã là thành viên lớp / Chủ lớp / Admin -> Nạp bảng tin 3 cột
        var postsRaw = await _context.BaiDangs
            .AsNoTrackingWithIdentityResolution()
            .Where(b => b.MaLop == lop.MaLop)
            .Include(b => b.MaNdNavigation)
                .ThenInclude(u => u.MaLoaiNavigation)
            .Include(b => b.MaNdNavigation)
                .ThenInclude(u => u.TrangThaiNangCap)
                    .ThenInclude(t => t!.MaGoiNavigation)
            .Include(b => b.Ghim)
            .Include(b => b.CamXucs)
            .Include(b => b.BinhLuans)
                .ThenInclude(c => c.MaNdNavigation)
                    .ThenInclude(u => u.TrangThaiNangCap)
                        .ThenInclude(t => t!.MaGoiNavigation)
            .OrderByDescending(b => b.Ghim != null)
            .ThenByDescending(b => b.ThoiGian)
            .ToListAsync();

        var pinnedPosts = postsRaw
            .Where(b => b.Ghim != null)
            .OrderByDescending(b => b.Ghim!.ThoiGian)
            .ToList();

        vm.DanhSachBaiDang = postsRaw.Select(b =>
        {
            var isPostAuthor = string.Equals(b.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
            return new PostCardVM
            {
                MaBai = b.MaBai,
                MaLop = b.MaLop,
                MaTacGia = b.MaNd,
                HoTenTacGia = b.MaNdNavigation?.HoTen ?? "Thành viên",
                VaiTroTacGia = string.Equals(b.MaNd, lop.MaNd, StringComparison.OrdinalIgnoreCase)
                    ? "Giáo viên chủ lớp"
                    : (b.MaNdNavigation?.MaLoaiNavigation?.TenLoai ?? "Thành viên"),
                AvatarTacGia = b.MaNdNavigation?.LayUrlAvatar() ?? "/images/default-avatar.svg",
                AvatarFrameTacGia = b.MaNdNavigation?.LayKhungAvatarCssClass() ?? string.Empty,
                ThoiGian = b.ThoiGian,
                NoiDung = b.NoiDung,
                DinhKemUrl = string.IsNullOrWhiteSpace(b.DinhKem) ? null : $"/courses/post/getFile?maBai={Uri.EscapeDataString(b.MaBai)}",
                DinhKemTenHienThi = CourseUploadHelper.ExtractDisplayFileName(b.DinhKem),
                TrangThaiMoTuongTac = b.TrangThai,
                DaGhim = b.Ghim != null,
                DaThich = b.CamXucs.Any(c => string.Equals(c.MaNd, maNd, StringComparison.OrdinalIgnoreCase)),
                SoLuotThich = b.CamXucs.Count,
                LaChuLop = laChuLop,
                CoQuyenQuanLyBai = laChuLop || laAdmin || isPostAuthor,
                BinhLuans = b.BinhLuans
                    .OrderBy(c => c.ThoiGian)
                    .Select(c => new PostCommentItemVM
                    {
                        MaBai = c.MaBai,
                        MaNd = c.MaNd,
                        HoTen = c.MaNdNavigation?.HoTen ?? "Thành viên",
                        AvatarUrl = c.MaNdNavigation?.LayUrlAvatar() ?? "/images/default-avatar.svg",
                        AvatarFrameCss = c.MaNdNavigation?.LayKhungAvatarCssClass() ?? string.Empty,
                        ThoiGian = c.ThoiGian,
                        NoiDung = c.NoiDung,
                        DinhKemUrl = string.IsNullOrWhiteSpace(c.DinhKem)
                            ? null
                            : $"/courses/post/getFile?maBai={Uri.EscapeDataString(c.MaBai)}&commentUser={Uri.EscapeDataString(c.MaNd)}&ticks={c.ThoiGian.Ticks}",
                        DinhKemTenHienThi = CourseUploadHelper.ExtractDisplayFileName(c.DinhKem),
                        CoQuyenXoa = laChuLop || laAdmin || string.Equals(c.MaNd, maNd, StringComparison.OrdinalIgnoreCase)
                    })
                    .ToList()
            };
        }).ToList();

        vm.Sidebar = new ClassroomSidebarVM
        {
            LopHoc = lop,
            LaChuLop = laChuLop,
            LaChuLopHoacAdmin = laChuLop || laAdmin,
            LaThanhVien = laHocVien,
            DanhSachBaiGhim = pinnedPosts,
            DanhSachThanhVien = lop.HocSinhThuocLops
                .Where(h => h.MaNdNavigation != null && !string.Equals(h.MaNd, lop.MaNd, StringComparison.OrdinalIgnoreCase))
                .OrderBy(h => h.NgayThamGia)
                .Select(h => h.MaNdNavigation)
                .ToList()
        };

        return View("Detail", vm);
    }

    // ==================== MÀN 18: ĐỔI THÔNG TIN LỚP HỌC (RBAC courses.edit + ROW-LEVEL OWNER ONLY) ====================

    [HttpGet("/courses/room/edit/{id}")]
    [HttpGet("/courses/room/editRoom/{id}")]
    [Authorize(Policy = PermissionCodes.CoursesEdit)]
    public async Task<IActionResult> EditRoom(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(id, asNoTracking: true);
        if (lop == null)
            return NotFound();

        // Row-Level Security: Chỉ chủ lớp mới được truy cập trang chỉnh sửa lớp (sai chủ lớp trả 403)
        if (!string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var vm = await BuildEditRoomViewModelAsync(lop);
        return View("EditRoom", vm);
    }

    [HttpPost("/courses/room/editRoom")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesEdit)]
    public async Task<IActionResult> EditRoom([FromForm] EditRoomVM model)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(model.MaLop, asNoTracking: false);
        if (lop == null)
            return NotFound();

        // Row-Level Security: Chỉ chủ lớp mới được phép cập nhật lớp học (sai chủ lớp trả 403)
        if (!string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(model.TenLop))
            ModelState.AddModelError(nameof(model.TenLop), "Vui lòng nhập tên lớp học.");

        var normalizedAlias = model.BiDanh?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedAlias) || !Regex.IsMatch(normalizedAlias, @"^[a-z0-9\-_]+$"))
        {
            ModelState.AddModelError(nameof(model.BiDanh), "Bí danh chỉ gồm chữ cái không dấu, chữ số, dấu gạch ngang hoặc gạch dưới.");
        }
        else if (await _context.LopHocs.AnyAsync(l => l.MaLop != lop.MaLop && l.BiDanh == normalizedAlias))
        {
            ModelState.AddModelError(nameof(model.BiDanh), $"Bí danh '{normalizedAlias}' đã thuộc về một lớp học khác.");
        }

        if (model.GiaTien < 0)
            ModelState.AddModelError(nameof(model.GiaTien), "Giá tiền không được nhỏ hơn 0.");

        if (model.ImgBiaFile != null && model.ImgBiaFile.Length > 0)
        {
            var upload = await CourseUploadHelper.SaveCoverImageAsync(
                model.ImgBiaFile,
                currentUser.LayGioiHanUploadMb(),
                _env);

            if (!upload.Ok)
            {
                ModelState.AddModelError(nameof(model.ImgBiaFile), upload.Error ?? "Ảnh bìa không hợp lệ.");
            }
            else
            {
                lop.ImgBia = upload.VirtualPath;
            }
        }

        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Dữ liệu cập nhật lớp học không hợp lệ.";
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = firstError });

            await PopulateEditRoomDisplayDataAsync(model, lop);
            return View("EditRoom", model);
        }

        lop.TenLop = model.TenLop.Trim();
        lop.BiDanh = normalizedAlias;
        lop.GiaTien = Math.Round(model.GiaTien, 0, MidpointRounding.AwayFromZero);
        lop.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();

        // Cập nhật danh sách Tag (bảng trung gian LopThuocTag)
        var selectedSet = new HashSet<string>(
            (model.SelectedTagIds ?? new List<string>()).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var validTagIds = await _context.Tags
            .AsNoTracking()
            .Where(t => selectedSet.Contains(t.MaTag))
            .Select(t => t.MaTag)
            .ToListAsync();
        var validSet = new HashSet<string>(validTagIds, StringComparer.OrdinalIgnoreCase);

        var toRemove = lop.LopThuocTags.Where(lt => !validSet.Contains(lt.MaTag)).ToList();
        if (toRemove.Count > 0)
            _context.LopThuocTags.RemoveRange(toRemove);

        var existingTagIds = new HashSet<string>(lop.LopThuocTags.Select(lt => lt.MaTag), StringComparer.OrdinalIgnoreCase);
        foreach (var tagId in validSet)
        {
            if (!existingTagIds.Contains(tagId))
            {
                _context.LopThuocTags.Add(new LopThuocTag
                {
                    MaLop = lop.MaLop,
                    MaTag = tagId
                });
            }
        }

        await _context.SaveChangesAsync();

        var detailUrl = $"/courses/room/detail/{lop.BiDanh}";
        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maLop = lop.MaLop,
                biDanh = lop.BiDanh,
                redirectUrl = detailUrl,
                message = "Đã lưu thay đổi thông tin lớp học!"
            });
        }

        TempData["SuccessMessage"] = "Đã lưu thay đổi thông tin lớp học!";
        return Redirect(detailUrl);
    }

    private async Task<EditRoomVM> BuildEditRoomViewModelAsync(LopHoc lop)
    {
        var vm = new EditRoomVM
        {
            MaLop = lop.MaLop,
            TenLop = lop.TenLop,
            BiDanh = lop.BiDanh,
            GiaTien = lop.GiaTien,
            MoTa = lop.MoTa,
            SelectedTagIds = lop.LopThuocTags.Select(lt => lt.MaTag).Distinct().ToList()
        };

        await PopulateEditRoomDisplayDataAsync(vm, lop);
        return vm;
    }

    private async Task PopulateEditRoomDisplayDataAsync(EditRoomVM vm, LopHoc lop)
    {
        vm.LopHoc = lop;
        vm.DanhSachTag = await _context.Tags.AsNoTracking().OrderBy(t => t.MaTag).ToListAsync();

        var pinnedPosts = await _context.BaiDangs
            .AsNoTracking()
            .Where(b => b.MaLop == lop.MaLop && b.Ghim != null)
            .Include(b => b.Ghim)
            .OrderByDescending(b => b.Ghim!.ThoiGian)
            .ToListAsync();

        vm.Sidebar = new ClassroomSidebarVM
        {
            LopHoc = lop,
            LaChuLop = true,
            LaChuLopHoacAdmin = true,
            LaThanhVien = true,
            DanhSachBaiGhim = pinnedPosts,
            DanhSachThanhVien = lop.HocSinhThuocLops
                .Where(h => h.MaNdNavigation != null && !string.Equals(h.MaNd, lop.MaNd, StringComparison.OrdinalIgnoreCase))
                .OrderBy(h => h.NgayThamGia)
                .Select(h => h.MaNdNavigation)
                .ToList()
        };
    }

    // ==================== THAM GIA LỚP HỌC (CHIA DOANH THU 90% GV / 10% NỀN TẢNG) ====================

    [HttpPost("/courses/room/setJoinRoom")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> SetJoinRoom([FromForm] string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(id, asNoTracking: false);
        if (lop == null)
            return NotFound();

        var detailUrl = $"/courses/room/detail/{lop.BiDanh}";

        if (!lop.TrangThai)
            return ReturnError("Lớp học hiện đang tạm khóa / ngừng hoạt động.", detailUrl);

        if (string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase)
            || lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, maNd, StringComparison.OrdinalIgnoreCase)))
        {
            if (IsAjaxRequest())
                return Json(new { success = true, alreadyJoined = true, redirectUrl = detailUrl, message = "Bạn đã ở trong lớp học này." });
            return Redirect(detailUrl);
        }

        var now = DateTime.Now;

        // Xử lý thu học phí từ Ví học viên (100%) và cộng 90% doanh thu vào Ví Giáo viên chủ lớp
        if (!lop.LaMienPhi)
        {
            var viHocVien = await _context.ViNguoiDungs.FirstOrDefaultAsync(v => v.MaNd == maNd);
            if (viHocVien == null)
            {
                viHocVien = new ViNguoiDung { MaNd = maNd, SoDu = 0m, NgayMo = now, TrangThai = true };
                _context.ViNguoiDungs.Add(viHocVien);
            }

            if (!viHocVien.TrangThai)
                return ReturnError("Ví tài khoản của bạn đang bị khóa, không thể thanh toán học phí.", detailUrl);

            if (!viHocVien.DuSoDu(lop.GiaTien))
            {
                var msg = $"Số dư ví không đủ ({viHocVien.DinhDangSoDu()} / cần {lop.DinhDangGiaTien()}). Vui lòng nạp thêm tiền vào ví!";
                if (IsAjaxRequest())
                    return BadRequest(new { success = false, insufficientBalance = true, message = msg });

                TempData["ErrorMessage"] = msg;
                return Redirect(detailUrl);
            }

            var gdHocVien = viHocVien.TruTien(lop.GiaTien, $"Phí tham gia lớp: {lop.TenLop}", now);
            _context.LichSuGiaoDichs.Add(gdHocVien);

            var doanhThuGiaoVien = lop.TinhDoanhThuGiaoVien();
            if (doanhThuGiaoVien > 0)
            {
                var viGiaoVien = await _context.ViNguoiDungs.FirstOrDefaultAsync(v => v.MaNd == lop.MaNd);
                if (viGiaoVien == null)
                {
                    viGiaoVien = new ViNguoiDung { MaNd = lop.MaNd, SoDu = 0m, NgayMo = now, TrangThai = true };
                    _context.ViNguoiDungs.Add(viGiaoVien);
                }

                var gdGiaoVien = viGiaoVien.CongTien(
                    doanhThuGiaoVien,
                    $"Nhận 90% học phí lớp {lop.TenLop} từ {currentUser.HoTen}",
                    now.AddMilliseconds(5));
                _context.LichSuGiaoDichs.Add(gdGiaoVien);
            }
        }

        _context.HocSinhThuocLops.Add(new HocSinhThuocLop
        {
            MaNd = maNd,
            MaLop = lop.MaLop,
            NgayThamGia = now
        });

        var maTb = await _context.SinhMaThongBaoMoiAsync();
        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = lop.MaNd,
            ThoiGian = DateTime.UtcNow,
            LoaiTb = "JOIN",
            TieuDe = "Thành viên mới",
            NoiDung = $"{currentUser.HoTen} vừa tham gia lớp: {lop.TenLop}",
            TrangThai = false,
            LienKet = detailUrl
        });

        await _context.SaveChangesAsync();

        var successMsg = lop.LaMienPhi
            ? $"Chào mừng bạn đã tham gia lớp {lop.TenLop}!"
            : $"Thanh toán {lop.DinhDangGiaTien()} thành công! Chào mừng bạn đến với lớp {lop.TenLop}.";

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                redirectUrl = detailUrl,
                message = successMsg
            });
        }

        TempData["SuccessMessage"] = successMsg;
        return Redirect(detailUrl);
    }

    // ==================== RỜI LỚP HỌC ====================

    [HttpPost("/courses/room/setLeaveRoom")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> SetLeaveRoom([FromForm] string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(id, asNoTracking: false);
        if (lop == null)
            return NotFound();

        if (string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
            return ReturnError("Giáo viên chủ lớp không thể rời khỏi lớp học do chính mình tạo.", $"/courses/room/detail/{lop.BiDanh}");

        var enrollment = await _context.HocSinhThuocLops
            .FirstOrDefaultAsync(h => h.MaLop == lop.MaLop && h.MaNd == maNd);

        if (enrollment != null)
        {
            _context.HocSinhThuocLops.Remove(enrollment);
            await _context.SaveChangesAsync();
        }

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                redirectUrl = "/courses/room",
                message = $"Bạn đã rời khỏi lớp {lop.TenLop}."
            });
        }

        TempData["SuccessMessage"] = $"Bạn đã rời khỏi lớp {lop.TenLop}.";
        return Redirect("/courses/room");
    }

    // ==================== ĐÁNH GIÁ & CHẤM SAO LỚP HỌC ====================

    [HttpPost("/courses/room/Rating")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> Rating([FromForm] RatingRoomInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        if (input.MucDo < 1 || input.MucDo > 5)
            return BadRequest(new { success = false, message = "Số sao đánh giá phải nằm trong khoảng từ 1 đến 5." });

        var lop = await FindCourseByIdOrAliasAsync(input.MaLop, asNoTracking: false);
        if (lop == null)
            return NotFound();

        if (string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Giáo viên chủ lớp không thể tự đánh giá lớp học của mình." });

        // Row-level check: Phải là học viên đã tham gia lớp mới được đánh giá
        var isEnrolled = lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
        if (!isEnrolled)
            return Forbid();

        var existing = await _context.DanhGiaLops
            .FirstOrDefaultAsync(d => d.MaLop == lop.MaLop && d.MaNd == maNd);

        if (existing != null)
        {
            existing.MucDo = input.MucDo;
            existing.GhiChu = string.IsNullOrWhiteSpace(input.GhiChu) ? null : input.GhiChu.Trim();
            existing.ThoiGian = DateTime.Now;
        }
        else
        {
            var maDg = await _context.SinhMaDanhGiaMoiAsync();
            _context.DanhGiaLops.Add(new DanhGiaLop
            {
                MaDg = maDg,
                MaNd = maNd,
                MaLop = lop.MaLop,
                MucDo = input.MucDo,
                GhiChu = string.IsNullOrWhiteSpace(input.GhiChu) ? null : input.GhiChu.Trim(),
                ThoiGian = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();

        var ratings = await _context.DanhGiaLops
            .AsNoTracking()
            .Where(d => d.MaLop == lop.MaLop)
            .Select(d => d.MucDo)
            .ToListAsync();

        var avg = ratings.Count == 0 ? 0.0 : Math.Round(ratings.Average(), 1);

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                averageRating = avg,
                reviewCount = ratings.Count,
                message = "Cảm ơn bạn đã đánh giá chất lượng lớp học!"
            });
        }

        TempData["SuccessMessage"] = "Cảm ơn bạn đã đánh giá chất lượng lớp học!";
        return Redirect($"/courses/room/detail/{lop.BiDanh}");
    }

    // ==================== THỐNG KÊ BÀI ĐĂNG & THÀNH VIÊN TRONG TUẦN ====================

    [HttpGet("/courses/room/getPostAndMemsOfWeek")]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> GetPostAndMemsOfWeek(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var lop = await FindCourseByIdOrAliasAsync(id, asNoTracking: true);
        if (lop == null)
            return NotFound();

        var laChuLop = string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
        var laHocVien = lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
        if (!laChuLop && !currentUser.LaAdmin && !laHocVien)
            return Forbid();

        var today = DateTime.Today;
        var windowStart = today.AddDays(-6);

        var recentPostDates = await _context.BaiDangs
            .AsNoTracking()
            .Where(b => b.MaLop == lop.MaLop && b.ThoiGian >= windowStart)
            .Select(b => b.ThoiGian)
            .ToListAsync();

        var recentMemberDates = lop.HocSinhThuocLops
            .Where(h => h.NgayThamGia >= windowStart)
            .Select(h => h.NgayThamGia)
            .ToList();

        var totalPosts = await _context.BaiDangs.CountAsync(b => b.MaLop == lop.MaLop);

        var daily = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = windowStart.AddDays(offset);
                return new
                {
                    date = date.ToString("dd/MM"),
                    posts = recentPostDates.Count(d => d.Date == date),
                    newMembers = recentMemberDates.Count(d => d.Date == date)
                };
            })
            .ToList();

        return Json(new
        {
            success = true,
            maLop = lop.MaLop,
            tenLop = lop.TenLop,
            postsThisWeek = recentPostDates.Count,
            newMembersThisWeek = recentMemberDates.Count,
            totalPosts,
            totalMembers = lop.HocSinhThuocLops.Count,
            averageRating = lop.TinhDiemDanhGiaTrungBinh(),
            totalReviews = lop.DanhGiaLops.Count,
            daily
        });
    }

    private IActionResult ReturnError(string message, string fallbackRedirectUrl)
    {
        if (IsAjaxRequest())
            return BadRequest(new { success = false, message });

        TempData["ErrorMessage"] = message;
        return Redirect(fallbackRedirectUrl);
    }
}
