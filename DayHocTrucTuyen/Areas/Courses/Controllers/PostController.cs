using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.Courses.Controllers;

[Area("Courses")]
[Authorize]
public class PostController : Controller
{
    private readonly DayHocTrucTuyenContext _context;
    private readonly IWebHostEnvironment _env;

    public PostController(DayHocTrucTuyenContext context, IWebHostEnvironment env)
    {
        _context = context;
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
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == maNd);
    }

    private static bool IsClassMemberOrAdmin(LopHoc lop, NguoiDung user)
    {
        return user.LaAdmin
            || string.Equals(lop.MaNd, user.MaNd, StringComparison.OrdinalIgnoreCase)
            || lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, user.MaNd, StringComparison.OrdinalIgnoreCase));
    }

    // ==================== ĐĂNG BÀI MỚI & ĐÍNH KÈM TÀI LIỆU ====================

    [HttpPost("/courses/post/createPost")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.PostsCreate)]
    public async Task<IActionResult> CreatePost([FromForm] CreatePostInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var lop = await _context.LopHocs
            .Include(l => l.HocSinhThuocLops)
            .FirstOrDefaultAsync(l => l.MaLop == input.MaLop || l.BiDanh == input.MaLop);

        if (lop == null)
            return NotFound();

        // Row-level check: Phải là thành viên lớp, Chủ lớp hoặc Admin
        if (!IsClassMemberOrAdmin(lop, currentUser))
            return Forbid();

        var detailUrl = $"/courses/room/detail/{lop.BiDanh}";

        if (!lop.TrangThai)
            return ReturnError("Lớp học hiện đang tạm khóa, không thể đăng bài mới.", detailUrl);

        var hasText = !string.IsNullOrWhiteSpace(input.NoiDung);
        var hasFile = input.DinhKemFile != null && input.DinhKemFile.Length > 0;
        if (!hasText && !hasFile)
            return ReturnError("Vui lòng nhập nội dung bài viết hoặc chọn tệp đính kèm.", detailUrl);

        string? dinhKemPath = null;
        if (hasFile)
        {
            var upload = await CourseUploadHelper.SaveAttachmentAsync(
                input.DinhKemFile!,
                $"posts/{lop.MaLop}",
                currentUser.LayGioiHanUploadMb(),
                _env);

            if (!upload.Ok)
                return ReturnError(upload.Error ?? "Không thể tải lên tệp đính kèm.", detailUrl);

            dinhKemPath = upload.VirtualPath;
        }

        var maBai = await _context.SinhMaBaiDangMoiAsync();
        var baiDang = new BaiDang
        {
            MaBai = maBai,
            MaLop = lop.MaLop,
            MaNd = maNd,
            ThoiGian = DateTime.Now,
            NoiDung = hasText ? input.NoiDung!.Trim() : $"Đã chia sẻ tệp đính kèm: {CourseUploadHelper.ExtractDisplayFileName(dinhKemPath)}",
            DinhKem = dinhKemPath,
            TrangThai = true
        };

        _context.BaiDangs.Add(baiDang);

        // Phát thông báo bài đăng mới cho toàn bộ thành viên khác trong lớp + chủ lớp
        var recipientIds = lop.HocSinhThuocLops
            .Select(h => h.MaNd)
            .Append(lop.MaNd)
            .Where(uid => !string.Equals(uid, maNd, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (recipientIds.Count > 0)
        {
            var currentTbCode = await _context.SinhMaThongBaoMoiAsync();
            var baseUtc = DateTime.UtcNow;
            for (int i = 0; i < recipientIds.Count; i++)
            {
                var tbCode = i == 0
                    ? currentTbCode
                    : DayHocTrucTuyenContext.TangMaDinhDang(currentTbCode, "TB", 5);
                currentTbCode = tbCode;

                _context.ThongBaos.Add(new ThongBao
                {
                    MaTb = tbCode,
                    MaNd = recipientIds[i],
                    ThoiGian = baseUtc.AddTicks(i),
                    LoaiTb = "POST",
                    TieuDe = "Bài đăng mới",
                    NoiDung = $"Từ lớp: {lop.TenLop}",
                    TrangThai = false,
                    LienKet = $"{detailUrl}#post-{maBai}"
                });
            }
        }

        await _context.SaveChangesAsync();

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maBai,
                redirectUrl = $"{detailUrl}#post-{maBai}",
                message = "Đã đăng bài viết mới lên bảng tin lớp học!"
            });
        }

        TempData["SuccessMessage"] = "Đã đăng bài viết mới lên bảng tin lớp học!";
        return Redirect($"{detailUrl}#post-{maBai}");
    }

    // ==================== THẢ / HỦY CẢM XÚC BÀI ĐĂNG ====================

    [HttpPost("/courses/post/setLikePost")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.PostsCreate)]
    public async Task<IActionResult> SetLikePost([FromForm] string maBai)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var bai = await _context.BaiDangs
            .Include(b => b.MaLopNavigation)
                .ThenInclude(l => l.HocSinhThuocLops)
            .Include(b => b.CamXucs)
            .FirstOrDefaultAsync(b => b.MaBai == maBai);

        if (bai == null)
            return NotFound();

        if (!IsClassMemberOrAdmin(bai.MaLopNavigation, currentUser))
            return Forbid();

        if (!bai.TrangThai)
            return BadRequest(new { success = false, message = "Bài đăng này hiện đang khóa tương tác." });

        var existingLike = bai.CamXucs.FirstOrDefault(c => string.Equals(c.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
        bool liked;
        if (existingLike != null)
        {
            _context.CamXucs.Remove(existingLike);
            liked = false;
        }
        else
        {
            _context.CamXucs.Add(new CamXuc
            {
                MaNd = maNd,
                MaBai = bai.MaBai,
                ThoiGian = DateTime.Now
            });
            liked = true;
        }

        await _context.SaveChangesAsync();
        var totalLikes = await _context.CamXucs.CountAsync(c => c.MaBai == bai.MaBai);

        return Json(new
        {
            success = true,
            liked,
            likeCount = totalLikes
        });
    }

    // ==================== GỬI BÌNH LUẬN (KÈM TỆP ĐÍNH KÈM TÙY CHỌN) ====================

    [HttpPost("/courses/post/createComment")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.PostsCreate)]
    public async Task<IActionResult> CreateComment([FromForm] CreateCommentInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var bai = await _context.BaiDangs
            .Include(b => b.MaLopNavigation)
                .ThenInclude(l => l.HocSinhThuocLops)
            .FirstOrDefaultAsync(b => b.MaBai == input.MaBai);

        if (bai == null)
            return NotFound();

        if (!IsClassMemberOrAdmin(bai.MaLopNavigation, currentUser))
            return Forbid();

        var detailUrl = $"/courses/room/detail/{bai.MaLopNavigation.BiDanh}#post-{bai.MaBai}";

        if (!bai.MaLopNavigation.TrangThai || !bai.TrangThai)
            return ReturnError("Bài đăng này đã bị khóa bình luận.", detailUrl);

        var hasText = !string.IsNullOrWhiteSpace(input.NoiDung);
        var hasFile = input.DinhKemFile != null && input.DinhKemFile.Length > 0;
        if (!hasText && !hasFile)
            return ReturnError("Vui lòng nhập nội dung bình luận hoặc đính kèm tệp.", detailUrl);

        string? dinhKemPath = null;
        if (hasFile)
        {
            var upload = await CourseUploadHelper.SaveAttachmentAsync(
                input.DinhKemFile!,
                $"comments/{bai.MaBai}",
                currentUser.LayGioiHanUploadMb(),
                _env);

            if (!upload.Ok)
                return ReturnError(upload.Error ?? "Không thể tải lên tệp đính kèm bình luận.", detailUrl);

            dinhKemPath = upload.VirtualPath;
        }

        var nowUtc = DateTime.UtcNow;
        var comment = new BinhLuan
        {
            MaBai = bai.MaBai,
            MaNd = maNd,
            ThoiGian = nowUtc,
            NoiDung = hasText ? input.NoiDung!.Trim() : $"Đính kèm tệp: {CourseUploadHelper.ExtractDisplayFileName(dinhKemPath)}",
            DinhKem = dinhKemPath
        };

        _context.BinhLuans.Add(comment);
        await _context.SaveChangesAsync();

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maBai = bai.MaBai,
                maNd,
                hoTen = currentUser.HoTen,
                avatarUrl = currentUser.LayUrlAvatar(),
                thoiGianFormatted = nowUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                ticks = nowUtc.Ticks,
                noiDung = comment.NoiDung,
                dinhKemUrl = dinhKemPath == null
                    ? null
                    : $"/courses/post/getFile?maBai={Uri.EscapeDataString(bai.MaBai)}&commentUser={Uri.EscapeDataString(maNd)}&ticks={nowUtc.Ticks}",
                dinhKemTen = CourseUploadHelper.ExtractDisplayFileName(dinhKemPath),
                message = "Đã gửi bình luận!"
            });
        }

        return Redirect(detailUrl);
    }

    // ==================== XÓA BÌNH LUẬN ====================

    [HttpGet("/courses/post/deleteComment")]
    [HttpPost("/courses/post/deleteComment")]
    [Authorize(Policy = PermissionCodes.PostsCreate)]
    public async Task<IActionResult> DeleteComment(string maBai, string? commentUser = null, long? ticks = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var targetUser = string.IsNullOrWhiteSpace(commentUser) ? maNd : commentUser.Trim();

        var comments = await _context.BinhLuans
            .Include(c => c.MaBaiNavigation)
                .ThenInclude(b => b.MaLopNavigation)
            .Where(c => c.MaBai == maBai && c.MaNd == targetUser)
            .ToListAsync();

        var comment = ticks.HasValue
            ? comments.FirstOrDefault(c => c.ThoiGian.Ticks == ticks.Value)
            : comments.OrderByDescending(c => c.ThoiGian).FirstOrDefault();

        if (comment == null)
            return NotFound();

        var laChuLop = string.Equals(comment.MaBaiNavigation.MaLopNavigation.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
        var laTacGiaBinhLuan = string.Equals(comment.MaNd, maNd, StringComparison.OrdinalIgnoreCase);

        if (!laTacGiaBinhLuan && !laChuLop && !currentUser.LaAdmin)
            return Forbid();

        var biDanh = comment.MaBaiNavigation.MaLopNavigation.BiDanh;
        _context.BinhLuans.Remove(comment);
        await _context.SaveChangesAsync();

        if (IsAjaxRequest())
            return Json(new { success = true, message = "Đã xóa bình luận." });

        return Redirect($"/courses/room/detail/{biDanh}#post-{maBai}");
    }

    // ==================== GHIM / BỎ GHIM BÀI VIẾT (RBAC courses.edit + ROW-LEVEL OWNER ONLY) ====================

    [HttpPost("/courses/post/setGhim")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.CoursesEdit)]
    public async Task<IActionResult> SetGhim([FromForm] string maBai)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var bai = await _context.BaiDangs
            .Include(b => b.MaLopNavigation)
            .Include(b => b.Ghim)
            .FirstOrDefaultAsync(b => b.MaBai == maBai);

        if (bai == null)
            return NotFound();

        // Row-Level Security: Chỉ chủ lớp mới được ghim hoặc bỏ ghim bài viết trong lớp (sai chủ lớp trả 403)
        if (!string.Equals(bai.MaLopNavigation.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        bool pinned;
        if (bai.Ghim != null)
        {
            _context.Ghims.Remove(bai.Ghim);
            pinned = false;
        }
        else
        {
            _context.Ghims.Add(new Ghim
            {
                MaBai = bai.MaBai,
                ThoiGian = DateTime.Now
            });
            pinned = true;
        }

        await _context.SaveChangesAsync();

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                pinned,
                message = pinned ? "Đã ghim bài viết lên mục Quan trọng!" : "Đã bỏ ghim bài viết."
            });
        }

        return Redirect($"/courses/room/detail/{bai.MaLopNavigation.BiDanh}#post-{bai.MaBai}");
    }

    // ==================== KHÓA / MỞ KHÓA TƯƠNG TÁC BÀI ĐĂNG ====================

    [HttpPost("/courses/post/setTrangThaiPost")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetTrangThaiPost([FromForm] string maBai)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var bai = await _context.BaiDangs
            .Include(b => b.MaLopNavigation)
            .FirstOrDefaultAsync(b => b.MaBai == maBai);

        if (bai == null)
            return NotFound();

        var laChuLop = string.Equals(bai.MaLopNavigation.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
        var laChuBai = string.Equals(bai.MaNd, maNd, StringComparison.OrdinalIgnoreCase);

        if (!laChuLop && !laChuBai && !currentUser.LaAdmin)
            return Forbid();

        bai.TrangThai = !bai.TrangThai;
        await _context.SaveChangesAsync();

        var msg = bai.TrangThai ? "Đã mở lại bình luận cho bài đăng." : "Đã khóa bình luận bài đăng.";
        if (IsAjaxRequest())
            return Json(new { success = true, trangThai = bai.TrangThai, message = msg });

        return Redirect($"/courses/room/detail/{bai.MaLopNavigation.BiDanh}#post-{bai.MaBai}");
    }

    // ==================== XÓA BÀI ĐĂNG ====================

    [HttpPost("/courses/post/deletePost")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePost([FromForm] string maBai)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var bai = await _context.BaiDangs
            .Include(b => b.MaLopNavigation)
            .Include(b => b.Ghim)
            .Include(b => b.CamXucs)
            .Include(b => b.BinhLuans)
            .FirstOrDefaultAsync(b => b.MaBai == maBai);

        if (bai == null)
            return NotFound();

        var laChuLop = string.Equals(bai.MaLopNavigation.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
        var laChuBai = string.Equals(bai.MaNd, maNd, StringComparison.OrdinalIgnoreCase);

        if (!laChuLop && !laChuBai && !currentUser.LaAdmin)
            return Forbid();

        var biDanh = bai.MaLopNavigation.BiDanh;

        if (bai.Ghim != null)
            _context.Ghims.Remove(bai.Ghim);
        if (bai.CamXucs.Count > 0)
            _context.CamXucs.RemoveRange(bai.CamXucs);
        if (bai.BinhLuans.Count > 0)
            _context.BinhLuans.RemoveRange(bai.BinhLuans);

        _context.BaiDangs.Remove(bai);
        await _context.SaveChangesAsync();

        if (IsAjaxRequest())
            return Json(new { success = true, message = "Đã xóa bài đăng khỏi lớp học." });

        return Redirect($"/courses/room/detail/{biDanh}");
    }

    // ==================== TẢI TỆP ĐÍNH KÈM BÀI ĐĂNG / BÌNH LUẬN ====================

    [HttpGet("/courses/post/getFile")]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> GetFile(string maBai, string? commentUser = null, long? ticks = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await LoadCurrentUserAsync(maNd);
        if (currentUser == null)
            return Challenge();

        var bai = await _context.BaiDangs
            .AsNoTracking()
            .Include(b => b.MaLopNavigation)
                .ThenInclude(l => l.HocSinhThuocLops)
            .Include(b => b.BinhLuans)
            .FirstOrDefaultAsync(b => b.MaBai == maBai);

        if (bai == null)
            return NotFound();

        // Row-level check: Chỉ thành viên lớp / Chủ lớp / Admin mới tải được tài liệu lớp
        if (!IsClassMemberOrAdmin(bai.MaLopNavigation, currentUser))
            return Forbid();

        string? virtualPath = bai.DinhKem;
        if (ticks.HasValue && !string.IsNullOrWhiteSpace(commentUser))
        {
            var matchedComment = bai.BinhLuans.FirstOrDefault(c =>
                string.Equals(c.MaNd, commentUser, StringComparison.OrdinalIgnoreCase) &&
                c.ThoiGian.Ticks == ticks.Value);
            virtualPath = matchedComment?.DinhKem;
        }

        var resolved = CourseUploadHelper.ResolveSafeUploadFile(virtualPath, _env);
        if (!resolved.Ok || resolved.PhysicalPath == null)
            return NotFound();

        return PhysicalFile(resolved.PhysicalPath, resolved.ContentType, resolved.DownloadName);
    }

    private IActionResult ReturnError(string message, string fallbackUrl)
    {
        if (IsAjaxRequest())
            return BadRequest(new { success = false, message });

        TempData["ErrorMessage"] = message;
        return Redirect(fallbackUrl);
    }
}
