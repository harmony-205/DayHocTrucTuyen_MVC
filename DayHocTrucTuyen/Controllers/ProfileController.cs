using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;
using DayHocTrucTuyen.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Controllers;

[Authorize]
[Route("profile")]
public class ProfileController : Controller
{
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5MB

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private static readonly HashSet<string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/pjpeg", "image/png", "image/gif", "image/webp"
    };

    private static readonly HashSet<string> AllowedGenders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Nam", "Nữ", "Khác"
    };

    private readonly DayHocTrucTuyenContext _context;
    private readonly IWebHostEnvironment _env;

    public ProfileController(DayHocTrucTuyenContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAjaxRequest() =>
        Request?.Headers != null
        && (string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers.Accept.Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase)));

    private static string ResolveRoleDisplayName(NguoiDung user) =>
        !string.IsNullOrWhiteSpace(user.MaLoaiNavigation?.TenLoai)
            ? user.MaLoaiNavigation.TenLoai
            : user.MaLoai switch
            {
                RoleCodes.Admin => "Quản trị viên",
                RoleCodes.GiaoVien => "Giáo viên",
                _ => "Học sinh"
            };

    private static string ResolveRoleDescription(NguoiDung user) => user.MaLoai switch
    {
        RoleCodes.Admin => "Người dùng đảm nhiệm vai trò quản lý toàn hệ thống. Có quyền quyết định cao nhất đối với tất cả thành viên của hệ thống.",
        RoleCodes.GiaoVien => "Giảng viên chịu trách nhiệm xây dựng lớp học, chia sẻ bài giảng tài liệu và tổ chức kiểm tra trắc nghiệm trực tuyến.",
        _ => "Học viên tham gia các lớp học trực tuyến, trao đổi trên bảng tin, làm bài thi và có thể đăng ký nâng cấp lên Giáo viên."
    };

    private string GetWebRootPath() =>
        !string.IsNullOrWhiteSpace(_env?.WebRootPath)
            ? _env.WebRootPath
            : Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

    private async Task<NguoiDung?> FindUserByIdOrAliasAsync(string idOrAlias)
    {
        var trimmed = idOrAlias.Trim();
        var lower = trimmed.ToLowerInvariant();

        return await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.PheDuyet)
            .Include(u => u.ViNguoiDung)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u =>
                u.MaNd == trimmed
                || (u.BiDanh != null && u.BiDanh.ToLower() == lower));
    }

    private async Task<ProfileStatsWidgetVM> BuildProfileStatsAsync(string targetMaNd)
    {
        var weekAgo = DateTime.Now.AddDays(-7);

        var tongThich = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == targetMaNd);
        var thichTuan = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == targetMaNd && t.ThoiGian >= weekAgo);
        var tongXem = await _context.XemTrangs.CountAsync(x => x.NguoiDung == targetMaNd);
        var xemTuan = await _context.XemTrangs.CountAsync(x => x.NguoiDung == targetMaNd && x.ThoiGian >= weekAgo);

        return new ProfileStatsWidgetVM
        {
            MaNd = targetMaNd,
            TongLuotThich = tongThich,
            LuotThichTuanNay = thichTuan,
            TongLuotGheTham = tongXem,
            LuotGheThamTuanNay = xemTuan
        };
    }

    // ==================== 1. MÀN 12: THÔNG TIN CÁ NHÂN (/profile/info/{id}) ====================

    [HttpGet("")]
    [HttpGet("info/{id?}")]
    public async Task<IActionResult> Info(string? id = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var lookupKey = string.IsNullOrWhiteSpace(id) ? currentUserId : id;
        var targetUser = await FindUserByIdOrAliasAsync(lookupKey);
        if (targetUser == null)
            return NotFound();

        var isOwnProfile = string.Equals(currentUserId, targetUser.MaNd, StringComparison.OrdinalIgnoreCase);

        // Ghi nhận lượt ghé thăm trang (XemTrang) khi người dùng khác truy cập hồ sơ
        if (!isOwnProfile)
        {
            var viewerExists = await _context.NguoiDungs.AnyAsync(u => u.MaNd == currentUserId);
            if (viewerExists)
            {
                var maXt = await _context.SinhMaXemTrangMoiAsync();
                _context.XemTrangs.Add(new XemTrang
                {
                    MaXt = maXt,
                    NguoiXem = currentUserId,
                    NguoiDung = targetUser.MaNd,
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }
        }

        var daYeuThich = !isOwnProfile && await _context.ThichTrangs
            .AnyAsync(t => t.NguoiDung == targetUser.MaNd && t.NguoiThich == currentUserId);

        var tenVaiTro = ResolveRoleDisplayName(targetUser);
        var stats = await BuildProfileStatsAsync(targetUser.MaNd);
        var coGoiHieuLuc = targetUser.DangCoGoiNangCapHieuLuc();

        var vm = new ProfileInfoVM
        {
            NguoiDung = targetUser,
            TenVaiTro = tenVaiTro,
            IsOwnProfile = isOwnProfile,
            DaYeuThich = daYeuThich,
            Header = new ProfileHeaderVM
            {
                NguoiDung = targetUser,
                TenVaiTro = tenVaiTro,
                SoDuViFormatted = targetUser.ViNguoiDung?.DinhDangSoDu() ?? "0 VNĐ",
                ShowWalletControls = false,
                ShowEditMediaControls = isOwnProfile,
                IsOwnProfile = isOwnProfile,
                DaYeuThich = daYeuThich
            },
            Stats = stats,
            CoGoiNangCapHieuLuc = coGoiHieuLuc,
            TenGoiNangCap = coGoiHieuLuc ? targetUser.TrangThaiNangCap?.MaGoiNavigation?.TenGoi : null,
            NgayHetHanGoi = coGoiHieuLuc ? targetUser.NgayHetHanGoiNangCap() : null,
            PheDuyetGiaoVien = isOwnProfile && targetUser.LaHocSinh ? targetUser.PheDuyet : null
        };

        ViewData["PageTitle"] = $"Hồ sơ: {targetUser.HoTen}";
        return View("Info", vm);
    }

    // ==================== 2. MÀN 13: CHỈNH SỬA THÔNG TIN (ROW-LEVEL SECURITY) ====================

    [HttpGet("edit/{id?}")]
    public async Task<IActionResult> Edit(string? id = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound();

        // Row-level Security: chỉ chính chủ mới được mở trang chỉnh sửa hồ sơ của mình
        if (!string.IsNullOrWhiteSpace(id))
        {
            var requested = id.Trim();
            var matchesId = string.Equals(requested, user.MaNd, StringComparison.OrdinalIgnoreCase);
            var matchesAlias = !string.IsNullOrWhiteSpace(user.BiDanh)
                && string.Equals(requested, user.BiDanh, StringComparison.OrdinalIgnoreCase);

            if (!matchesId && !matchesAlias)
                return Forbid();
        }

        var vm = BuildEditViewModel(user);
        ViewData["PageTitle"] = $"Hồ sơ: {user.HoTen}";
        return View("Edit", vm);
    }

    [HttpPost("setUpdate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUpdate(ProfileEditVM model)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        // Row-level Security: chặn tuyệt đối trường hợp cố tình truyền MaNd của người khác
        if (!string.IsNullOrWhiteSpace(model.MaNd)
            && !string.Equals(model.MaNd.Trim(), currentUserId, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        // Luôn nạp bản ghi theo ClaimTypes.NameIdentifier (không bao giờ tin cậy ID gửi từ client)
        var user = await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound();

        if (model.NgaySinh.HasValue && (model.NgaySinh.Value.Date > DateTime.Today || model.NgaySinh.Value.Year < 1900))
        {
            ModelState.AddModelError(nameof(model.NgaySinh), "Ngày sinh không hợp lệ.");
        }

        if (!string.IsNullOrWhiteSpace(model.GioiTinh) && !AllowedGenders.Contains(model.GioiTinh.Trim()))
        {
            ModelState.AddModelError(nameof(model.GioiTinh), "Giới tính chỉ nhận giá trị Nam, Nữ hoặc Khác.");
        }

        var normalizedAlias = string.IsNullOrWhiteSpace(model.BiDanh) ? null : model.BiDanh.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedAlias))
        {
            var lowerAlias = normalizedAlias.ToLowerInvariant();
            var aliasUsed = await _context.NguoiDungs.AnyAsync(u =>
                u.MaNd != currentUserId
                && ((u.BiDanh != null && u.BiDanh.ToLower() == lowerAlias) || u.MaNd.ToLower() == lowerAlias));

            if (aliasUsed)
            {
                ModelState.AddModelError(nameof(model.BiDanh), "Bí danh này đã được người dùng khác sử dụng.");
            }
        }

        if (!ModelState.IsValid)
        {
            if (IsAjaxRequest())
            {
                var firstErr = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                    ?? "Dữ liệu cập nhật không hợp lệ.";
                return BadRequest(new { success = false, message = firstErr });
            }

            PopulateStaticEditMetadata(model, user);
            ViewData["PageTitle"] = $"Hồ sơ: {user.HoTen}";
            return View("Edit", model);
        }

        // Chỉ cập nhật đúng các trường hồ sơ cho phép (chống Over-posting MaLoai / TrangThai / Email / MatKhau)
        user.HoLot = string.IsNullOrWhiteSpace(model.HoLot) ? null : model.HoLot.Trim();
        user.Ten = model.Ten.Trim();
        user.NgaySinh = model.NgaySinh!.Value.Date;
        user.GioiTinh = model.GioiTinh.Trim();
        user.Sdt = model.Sdt.Trim();
        user.BiDanh = normalizedAlias;
        user.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();

        await _context.SaveChangesAsync();

        var redirectUrl = $"/profile/info/{user.MaNd}";
        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                message = "Cập nhật thông tin cá nhân thành công!",
                redirectUrl
            });
        }

        if (TempData != null)
            TempData["ProfileSuccess"] = "Cập nhật thông tin cá nhân thành công!";

        return Redirect(redirectUrl);
    }

    // ==================== 3. ĐỔI ẢNH ĐẠI DIỆN (setAvt) & ẢNH BÌA (setBg) ====================

    [HttpGet("setAvt")]
    public IActionResult SetAvt()
    {
        var currentUserId = GetCurrentUserId();
        return Redirect(string.IsNullOrWhiteSpace(currentUserId) ? "/account/getLogin" : $"/profile/info/{currentUserId}");
    }

    [HttpPost("setAvt")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvt(IFormFile? file, string? maNd = null)
    {
        return await HandleProfileImageUploadAsync(file, maNd, isCover: false);
    }

    [HttpGet("setBg")]
    public IActionResult SetBg()
    {
        var currentUserId = GetCurrentUserId();
        return Redirect(string.IsNullOrWhiteSpace(currentUserId) ? "/account/getLogin" : $"/profile/info/{currentUserId}");
    }

    [HttpPost("setBg")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetBg(IFormFile? file, string? maNd = null)
    {
        return await HandleProfileImageUploadAsync(file, maNd, isCover: true);
    }

    private async Task<IActionResult> HandleProfileImageUploadAsync(IFormFile? file, string? targetMaNd, bool isCover)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        // Row-level Security: chỉ chính chủ mới được đổi ảnh đại diện / ảnh bìa của mình
        if (!string.IsNullOrWhiteSpace(targetMaNd)
            && !string.Equals(targetMaNd.Trim(), currentUserId, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        file ??= Request?.Form?.Files?.FirstOrDefault();
        var label = isCover ? "ảnh bìa" : "ảnh đại diện";

        if (file == null || file.Length == 0)
            return RespondImageError($"Vui lòng chọn tệp {label} để tải lên.", currentUserId);

        if (file.Length > MaxImageSizeBytes)
            return RespondImageError($"Dung lượng {label} không được vượt quá 5MB.", currentUserId);

        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? string.Empty;
        if (!AllowedImageExtensions.Contains(extension)
            || (!string.IsNullOrWhiteSpace(file.ContentType) && !AllowedImageContentTypes.Contains(file.ContentType)))
        {
            return RespondImageError("Chỉ chấp nhận tệp hình ảnh định dạng JPG, PNG, GIF hoặc WEBP.", currentUserId);
        }

        var user = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.MaNd == currentUserId);
        if (user == null)
            return NotFound();

        var subFolder = isCover ? "covers" : "avatars";
        var uploadDir = Path.Combine(GetWebRootPath(), "uploads", subFolder);
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{currentUserId}_{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(physicalPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var oldRelativeUrl = isCover ? user.ImgBg : user.ImgAvt;
        var newRelativeUrl = $"/uploads/{subFolder}/{fileName}";

        if (isCover)
            user.ImgBg = newRelativeUrl;
        else
            user.ImgAvt = newRelativeUrl;

        await _context.SaveChangesAsync();
        TryDeleteOldUpload(oldRelativeUrl, subFolder);

        var successMsg = isCover ? "Cập nhật ảnh bìa thành công!" : "Cập nhật ảnh đại diện thành công!";
        if (IsAjaxRequest())
        {
            return Json(new { success = true, url = newRelativeUrl, message = successMsg });
        }

        if (TempData != null)
            TempData["ProfileSuccess"] = successMsg;

        return Redirect($"/profile/info/{currentUserId}");
    }

    private IActionResult RespondImageError(string message, string currentUserId)
    {
        if (IsAjaxRequest())
            return BadRequest(new { success = false, message });

        if (TempData != null)
            TempData["ProfileError"] = message;

        return Redirect($"/profile/info/{currentUserId}");
    }

    private void TryDeleteOldUpload(string? oldRelativeUrl, string expectedSubFolder)
    {
        if (string.IsNullOrWhiteSpace(oldRelativeUrl))
            return;

        var prefix = $"/uploads/{expectedSubFolder}/";
        if (!oldRelativeUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = Path.GetFileName(oldRelativeUrl);
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        var oldPath = Path.Combine(GetWebRootPath(), "uploads", expectedSubFolder, fileName);
        if (System.IO.File.Exists(oldPath))
        {
            try
            {
                System.IO.File.Delete(oldPath);
            }
            catch
            {
                // Bỏ qua lỗi xóa tệp cũ nếu tệp đang bị khóa
            }
        }
    }

    // ==================== 4. THÍCH TRANG CÁ NHÂN (ThichTrang) ====================

    [HttpPost("toggleLike")]
    [HttpPost("setLike")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLike(string? targetMaNd, string? id = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var resolvedTarget = !string.IsNullOrWhiteSpace(targetMaNd) ? targetMaNd.Trim() : id?.Trim();
        if (string.IsNullOrWhiteSpace(resolvedTarget))
            return BadRequest(new { success = false, message = "Thiếu mã người dùng cần yêu thích." });

        if (string.Equals(currentUserId, resolvedTarget, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Bạn không thể tự yêu thích trang cá nhân của chính mình." });

        var targetExists = await _context.NguoiDungs.AnyAsync(u => u.MaNd == resolvedTarget);
        if (!targetExists)
            return NotFound(new { success = false, message = "Không tìm thấy người dùng." });

        var existing = await _context.ThichTrangs
            .FirstOrDefaultAsync(t => t.NguoiDung == resolvedTarget && t.NguoiThich == currentUserId);

        bool liked;
        if (existing != null)
        {
            _context.ThichTrangs.Remove(existing);
            liked = false;
        }
        else
        {
            var maYt = await _context.SinhMaYeuThichMoiAsync();
            _context.ThichTrangs.Add(new ThichTrang
            {
                MaYt = maYt,
                NguoiDung = resolvedTarget,
                NguoiThich = currentUserId,
                ThoiGian = DateTime.Now
            });
            liked = true;
        }

        await _context.SaveChangesAsync();

        var weekAgo = DateTime.Now.AddDays(-7);
        var tongLuotThich = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == resolvedTarget);
        var luotThichTuanNay = await _context.ThichTrangs.CountAsync(t => t.NguoiDung == resolvedTarget && t.ThoiGian >= weekAgo);

        return Json(new
        {
            success = true,
            liked,
            tongLuotThich,
            luotThichTuanNay,
            message = liked ? "Đã yêu thích trang cá nhân." : "Đã bỏ yêu thích trang cá nhân."
        });
    }

    // ==================== 5. LUỒNG HỌC SINH ĐĂNG KÝ LÀM GIÁO VIÊN (PheDuyet) ====================

    [Authorize(Roles = "Student")]
    [HttpPost("regisTeacher")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisTeacher(string? ghiChu = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .Include(u => u.PheDuyet)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound(new { success = false, message = "Không tìm thấy tài khoản." });

        // Phòng thủ nhiều lớp phía Server: chỉ tài khoản vai trò Học sinh mới được gửi yêu cầu nâng cấp Giáo viên
        if (!user.LaHocSinh)
            return Forbid();

        var cleanNote = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        if (cleanNote != null && cleanNote.Length > 500)
            cleanNote = cleanNote[..500];

        if (user.PheDuyet != null)
        {
            if (user.PheDuyet.TrangThai == 0)
            {
                return Json(new
                {
                    success = false,
                    state = 0,
                    message = "Bạn đã gửi yêu cầu đăng ký làm Giáo viên và đang chờ Quản trị viên xét duyệt."
                });
            }

            if (user.PheDuyet.TrangThai == 1)
            {
                return Json(new
                {
                    success = false,
                    state = 1,
                    message = "Yêu cầu đăng ký làm Giáo viên của bạn đã được phê duyệt."
                });
            }

            // Nếu trước đó bị từ chối (TrangThai == 2), cho phép gửi lại hồ sơ mới
            user.PheDuyet.TrangThai = 0;
            user.PheDuyet.NgayDangKy = DateTime.Now;
            user.PheDuyet.GhiChu = cleanNote;
        }
        else
        {
            _context.PheDuyets.Add(new PheDuyet
            {
                MaNd = currentUserId,
                NgayDangKy = DateTime.Now,
                TrangThai = 0,
                GhiChu = cleanNote
            });
        }

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            state = 0,
            stateText = "Đang chờ phê duyệt",
            ngayDangKy = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            message = "Đã gửi yêu cầu đăng ký làm Giáo viên! Vui lòng chờ Quản trị viên xét duyệt."
        });
    }

    [Authorize(Roles = "Student")]
    [HttpPost("getStateTeacher")]
    [HttpGet("getStateTeacher")]
    public async Task<IActionResult> GetStateTeacher()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.PheDuyet)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound(new { success = false, message = "Không tìm thấy tài khoản." });

        if (!user.LaHocSinh)
            return Forbid();

        if (user.PheDuyet == null)
        {
            return Json(new
            {
                success = true,
                hasRequest = false,
                state = -1,
                stateText = "Chưa đăng ký",
                ngayDangKy = (string?)null,
                ghiChu = (string?)null
            });
        }

        var stateText = user.PheDuyet.TrangThai switch
        {
            0 => "Đang chờ phê duyệt",
            1 => "Đã phê duyệt",
            2 => "Đã bị từ chối",
            _ => "Không xác định"
        };

        return Json(new
        {
            success = true,
            hasRequest = true,
            state = user.PheDuyet.TrangThai,
            stateText,
            ngayDangKy = user.PheDuyet.NgayDangKy.ToString("dd/MM/yyyy HH:mm"),
            ghiChu = user.PheDuyet.GhiChu
        });
    }

    [Authorize(Roles = "Student")]
    [HttpPost("cancelTeacher")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelTeacher()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .Include(u => u.PheDuyet)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound(new { success = false, message = "Không tìm thấy tài khoản." });

        if (!user.LaHocSinh)
            return Forbid();

        if (user.PheDuyet == null || user.PheDuyet.TrangThai != 0)
        {
            return Json(new
            {
                success = false,
                message = "Không có yêu cầu đăng ký làm Giáo viên nào đang chờ duyệt để hủy."
            });
        }

        _context.PheDuyets.Remove(user.PheDuyet);
        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            state = -1,
            message = "Đã hủy yêu cầu đăng ký làm Giáo viên."
        });
    }

    [Authorize(Roles = "Student")]
    [HttpPost("viewReason")]
    [HttpGet("viewReason")]
    public async Task<IActionResult> ViewReason()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.PheDuyet)
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);

        if (user == null)
            return NotFound(new { success = false, message = "Không tìm thấy tài khoản." });

        if (!user.LaHocSinh)
            return Forbid();

        if (user.PheDuyet == null || user.PheDuyet.TrangThai != 2)
        {
            return Json(new
            {
                success = false,
                message = "Hiện không có thông tin lý do từ chối xét duyệt Giáo viên."
            });
        }

        return Json(new
        {
            success = true,
            reason = string.IsNullOrWhiteSpace(user.PheDuyet.GhiChu)
                ? "Quản trị viên chưa để lại ghi chú cụ thể cho lần từ chối này."
                : user.PheDuyet.GhiChu,
            ngayDangKy = user.PheDuyet.NgayDangKy.ToString("dd/MM/yyyy HH:mm")
        });
    }

    // ==================== HELPER DỰNG VIEWMODEL CHỈNH SỬA ====================

    private static ProfileEditVM BuildEditViewModel(NguoiDung user)
    {
        var vm = new ProfileEditVM
        {
            MaNd = user.MaNd,
            HoLot = user.HoLot,
            Ten = user.Ten,
            NgaySinh = user.NgaySinh ?? new DateTime(2005, 1, 1),
            GioiTinh = string.IsNullOrWhiteSpace(user.GioiTinh) ? "Nam" : user.GioiTinh,
            Sdt = user.Sdt ?? string.Empty,
            BiDanh = user.BiDanh,
            MoTa = user.MoTa
        };
        PopulateStaticEditMetadata(vm, user);
        return vm;
    }

    private static void PopulateStaticEditMetadata(ProfileEditVM vm, NguoiDung user)
    {
        vm.MaNd = user.MaNd;
        vm.HoTenHienTai = user.HoTen;
        vm.TenVaiTro = ResolveRoleDisplayName(user);
        vm.MoTaVaiTro = ResolveRoleDescription(user);
        vm.AvatarUrl = user.LayUrlAvatar();
        vm.AvatarFrameCss = user.LayKhungAvatarCssClass();
        vm.Email = user.Email;
    }
}
