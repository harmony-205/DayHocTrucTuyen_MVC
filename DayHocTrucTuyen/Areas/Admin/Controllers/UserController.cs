using System.Globalization;
using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/user")]
public class UserController : Controller
{
    private readonly DayHocTrucTuyenContext _context;
    private readonly IPermissionService _permissionService;

    public UserController(DayHocTrucTuyenContext context, IPermissionService permissionService)
    {
        _context = context;
        _permissionService = permissionService;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    private static string ResolveRoleName(NguoiDung u) =>
        !string.IsNullOrWhiteSpace(u.MaLoaiNavigation?.TenLoai)
            ? u.MaLoaiNavigation.TenLoai
            : u.MaLoai switch
            {
                RoleCodes.Admin => "Quản trị viên",
                RoleCodes.GiaoVien => "Giáo viên",
                _ => "Học sinh"
            };

    // ==================== 1. MÀN 9: QUẢN LÝ NGƯỜI DÙNG (users.manage) ====================

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpGet("")]
    [HttpGet("List")]
    public async Task<IActionResult> List()
    {
        var vm = new AdminUserListPageVM
        {
            TongNguoiDung = await _context.NguoiDungs.CountAsync(u => u.MaLoai != RoleCodes.Admin),
            DangHoatDong = await _context.NguoiDungs.CountAsync(u => u.MaLoai != RoleCodes.Admin && u.TrangThai),
            BiKhoa = await _context.NguoiDungs.CountAsync(u => u.MaLoai != RoleCodes.Admin && !u.TrangThai),
            ChoDuyetGiaoVien = await _context.PheDuyets.CountAsync(p => p.TrangThai == 0)
        };

        ViewData["PageTitle"] = "QUẢN LÝ NGƯỜI DÙNG";
        return View("List", vm);
    }

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpGet("getList")]
    public async Task<IActionResult> GetList(
        string? search = null,
        string? role = null,
        string? status = null,
        string? sort = "maNd",
        string? order = "asc",
        int offset = 0,
        int limit = 10)
    {
        var currentUserId = GetCurrentUserId();
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.MaLoaiNavigation)
            .Where(u => u.MaLoai != RoleCodes.Admin);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var r = role.Trim();
            query = query.Where(u => u.MaLoai == r);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToLowerInvariant();
            if (st is "active" or "true" or "1")
                query = query.Where(u => u.TrangThai);
            else if (st is "locked" or "false" or "0")
                query = query.Where(u => !u.TrangThai);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.MaNd.ToLower().Contains(kw)
                || u.Ten.ToLower().Contains(kw)
                || (u.HoLot != null && u.HoLot.ToLower().Contains(kw))
                || u.Email.ToLower().Contains(kw)
                || (u.Sdt != null && u.Sdt.ToLower().Contains(kw)));
        }

        var total = await query.CountAsync();
        var isDesc = string.Equals(order, "desc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "hoten" => isDesc
                ? query.OrderByDescending(u => u.Ten).ThenByDescending(u => u.HoLot)
                : query.OrderBy(u => u.Ten).ThenBy(u => u.HoLot),
            "email" => isDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            "tenloai" or "maloai" => isDesc ? query.OrderByDescending(u => u.MaLoai) : query.OrderBy(u => u.MaLoai),
            "trangthai" => isDesc ? query.OrderByDescending(u => u.TrangThai) : query.OrderBy(u => u.TrangThai),
            "ngaytao" => isDesc ? query.OrderByDescending(u => u.NgayTao) : query.OrderBy(u => u.NgayTao),
            _ => isDesc ? query.OrderByDescending(u => u.MaNd) : query.OrderBy(u => u.MaNd)
        };

        var items = await query.Skip(offset).Take(limit).ToListAsync();

        var rows = items.Select(u => new
        {
            maNd = u.MaNd,
            imgAvt = u.LayUrlAvatar(),
            hoTen = u.HoTen,
            email = u.Email,
            sdt = u.Sdt ?? string.Empty,
            maLoai = u.MaLoai,
            tenLoai = ResolveRoleName(u),
            trangThai = u.TrangThai,
            trangThaiText = u.TrangThai ? "Hoạt động" : "Bị khóa",
            ngayTao = u.NgayTao.ToString("dd/MM/yyyy"),
            isCurrentUser = string.Equals(u.MaNd, currentUserId, StringComparison.OrdinalIgnoreCase)
        }).ToList();

        return Json(new { total, rows });
    }

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpPost("LockUser")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LockUser([FromForm] LockUserRequestVM model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.MaNd))
            return BadRequest(new { success = false, message = "Thiếu mã người dùng cần khóa/mở khóa." });

        var currentUserId = GetCurrentUserId();
        var targetId = model.MaNd.Trim();

        if (string.Equals(targetId, currentUserId, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Không thể tự khóa tài khoản Quản trị viên đang đăng nhập." });

        var target = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.MaNd == targetId);
        if (target == null)
            return NotFound(new { success = false, message = "Không tìm thấy người dùng." });

        if (target.LaAdmin)
            return BadRequest(new { success = false, message = "Không thể khóa tài khoản có vai trò Quản trị viên." });

        var newStatus = model.TrangThai ?? !target.TrangThai;
        target.TrangThai = newStatus;

        var now = DateTime.Now;
        var maTb = await _context.SinhMaThongBaoMoiAsync();
        var reasonText = string.IsNullOrWhiteSpace(model.LyDo) ? string.Empty : $" Lý do: {model.LyDo.Trim()}";
        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = target.MaNd,
            ThoiGian = now,
            LoaiTb = "ADMIN",
            TieuDe = newStatus ? "Tài khoản đã được mở khóa" : "Tài khoản đã bị khóa",
            NoiDung = newStatus
                ? $"Quản trị viên đã mở khóa tài khoản của bạn.{reasonText}"
                : $"Quản trị viên đã khóa tài khoản của bạn.{reasonText}",
            TrangThai = false,
            LienKet = $"/profile/info/{target.MaNd}"
        });

        await _context.SaveChangesAsync();

        // Làm mới cache RBAC ngay lập tức để thu hồi hoặc khôi phục quyền động tức thời
        _permissionService.InvalidateUserCache(target.MaNd);

        return Json(new
        {
            success = true,
            maNd = target.MaNd,
            trangThai = target.TrangThai,
            trangThaiText = target.TrangThai ? "Hoạt động" : "Bị khóa",
            message = target.TrangThai
                ? $"Đã mở khóa tài khoản {target.HoTen} ({target.MaNd})."
                : $"Đã khóa tài khoản {target.HoTen} ({target.MaNd})."
        });
    }

    // ==================== 2. PHÊ DUYỆT NÂNG CẤP GIÁO VIÊN (users.manage + users.approve) ====================

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpGet("Approve")]
    public async Task<IActionResult> Approve()
    {
        var vm = new AdminApprovePageVM
        {
            DangChoDuyet = await _context.PheDuyets.CountAsync(p => p.TrangThai == 0),
            DaChapThuan = await _context.PheDuyets.CountAsync(p => p.TrangThai == 1),
            DaTuChoi = await _context.PheDuyets.CountAsync(p => p.TrangThai == 2)
        };

        ViewData["PageTitle"] = "PHÊ DUYỆT GIÁO VIÊN";
        return View("Approve", vm);
    }

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpGet("getApprove")]
    public async Task<IActionResult> GetApprove(
        string? search = null,
        string? status = "0",
        string? sort = "ngayDangKy",
        string? order = "desc",
        int offset = 0,
        int limit = 10)
    {
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.PheDuyets
            .AsNoTracking()
            .Include(p => p.MaNdNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            if (int.TryParse(status.Trim(), out var stInt))
                query = query.Where(p => p.TrangThai == stInt);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.MaNd.ToLower().Contains(kw)
                || p.MaNdNavigation.Ten.ToLower().Contains(kw)
                || (p.MaNdNavigation.HoLot != null && p.MaNdNavigation.HoLot.ToLower().Contains(kw))
                || p.MaNdNavigation.Email.ToLower().Contains(kw)
                || (p.GhiChu != null && p.GhiChu.ToLower().Contains(kw)));
        }

        var total = await query.CountAsync();
        var isAsc = string.Equals(order, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "mand" => isAsc ? query.OrderBy(p => p.MaNd) : query.OrderByDescending(p => p.MaNd),
            "trangthai" => isAsc ? query.OrderBy(p => p.TrangThai) : query.OrderByDescending(p => p.TrangThai),
            _ => isAsc ? query.OrderBy(p => p.NgayDangKy) : query.OrderByDescending(p => p.NgayDangKy)
        };

        var items = await query.Skip(offset).Take(limit).ToListAsync();

        var rows = items.Select(p => new
        {
            maNd = p.MaNd,
            imgAvt = p.MaNdNavigation.LayUrlAvatar(),
            hoTen = p.MaNdNavigation.HoTen,
            email = p.MaNdNavigation.Email,
            sdt = p.MaNdNavigation.Sdt ?? string.Empty,
            ngayDangKy = p.NgayDangKy.ToString("dd/MM/yyyy HH:mm"),
            trangThai = p.TrangThai,
            trangThaiText = p.TrangThai switch
            {
                1 => "Đã chấp thuận",
                2 => "Đã từ chối",
                _ => "Chờ duyệt"
            },
            ghiChu = p.GhiChu ?? string.Empty
        }).ToList();

        return Json(new { total, rows });
    }

    [RequirePermission(PermissionCodes.UsersManage)]
    [HttpPost("setApprove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetApprove([FromForm] ApproveTeacherRequestVM model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.MaNd))
            return BadRequest(new { success = false, message = "Thiếu mã người dùng cần phê duyệt." });

        var targetId = model.MaNd.Trim();
        var pheDuyet = await _context.PheDuyets
            .Include(p => p.MaNdNavigation)
            .FirstOrDefaultAsync(p => p.MaNd == targetId);

        if (pheDuyet == null)
            return NotFound(new { success = false, message = "Không tìm thấy hồ sơ yêu cầu nâng cấp Giáo viên." });

        if (pheDuyet.TrangThai != 0)
            return BadRequest(new { success = false, message = "Hồ sơ yêu cầu này đã được xử lý trước đó." });

        var now = DateTime.Now;
        var maTb = await _context.SinhMaThongBaoMoiAsync();

        if (model.Approve)
        {
            pheDuyet.TrangThai = 1;
            pheDuyet.GhiChu = string.IsNullOrWhiteSpace(model.GhiChu)
                ? "Đã được Quản trị viên phê duyệt nâng cấp lên Giáo viên."
                : model.GhiChu.Trim();
            pheDuyet.MaNdNavigation.MaLoai = RoleCodes.GiaoVien;

            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = targetId,
                ThoiGian = now,
                LoaiTb = "ADMIN",
                TieuDe = "Chúc mừng! Yêu cầu trở thành Giáo viên đã được duyệt",
                NoiDung = "Tài khoản của bạn đã được nâng cấp lên vai trò Giáo viên. Bạn có thể tạo lớp học và tổ chức thi ngay bây giờ.",
                TrangThai = false,
                LienKet = $"/profile/info/{targetId}"
            });
        }
        else
        {
            var reason = model.GhiChu?.Trim();
            if (string.IsNullOrWhiteSpace(reason))
                return BadRequest(new { success = false, message = "Vui lòng nhập lý do từ chối yêu cầu nâng cấp Giáo viên." });

            pheDuyet.TrangThai = 2;
            pheDuyet.GhiChu = reason;

            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = targetId,
                ThoiGian = now,
                LoaiTb = "ADMIN",
                TieuDe = "Yêu cầu nâng cấp Giáo viên bị từ chối",
                NoiDung = $"Hồ sơ đăng ký làm Giáo viên của bạn chưa được chấp thuận. Lý do: {reason}",
                TrangThai = false,
                LienKet = $"/profile/info/{targetId}"
            });
        }

        await _context.SaveChangesAsync();

        // Cập nhật cache phân quyền RBAC động ngay lập tức khi đổi vai trò
        if (model.Approve)
            _permissionService.InvalidateUserCache(targetId);

        return Json(new
        {
            success = true,
            maNd = targetId,
            trangThai = pheDuyet.TrangThai,
            message = model.Approve
                ? $"Đã phê duyệt {pheDuyet.MaNdNavigation.HoTen} trở thành Giáo viên."
                : $"Đã từ chối yêu cầu của {pheDuyet.MaNdNavigation.HoTen}."
        });
    }

    // ==================== 3. DUYỆT / TỪ CHỐI RÚT TIỀN (payments.approve) ====================

    [RequirePermission(PermissionCodes.PaymentsApprove)]
    [HttpGet("GiveMoney")]
    public async Task<IActionResult> GiveMoney()
    {
        var pendingSum = await _context.YeuCauThanhToans
            .Where(y => y.TrangThai == 0)
            .SumAsync(y => (decimal?)y.SoTien) ?? 0m;

        var vm = new AdminGiveMoneyPageVM
        {
            DangChoXuLy = await _context.YeuCauThanhToans.CountAsync(y => y.TrangThai == 0),
            DaChuyenTien = await _context.YeuCauThanhToans.CountAsync(y => y.TrangThai == 1),
            DaTuChoiHoanTien = await _context.YeuCauThanhToans.CountAsync(y => y.TrangThai == 2),
            TongTienChoDuyet = pendingSum,
            TongTienChoDuyetFormatted = NguoiDung.DinhDangTienTe(pendingSum)
        };

        ViewData["PageTitle"] = "CHUYỂN TIỀN NGƯỜI DÙNG";
        return View("GiveMoney", vm);
    }

    [RequirePermission(PermissionCodes.PaymentsApprove)]
    [HttpGet("getGiveMoney")]
    public async Task<IActionResult> GetGiveMoney(
        string? search = null,
        string? status = "0",
        string? sort = "thoiGian",
        string? order = "desc",
        int offset = 0,
        int limit = 10)
    {
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        var query = _context.YeuCauThanhToans
            .AsNoTracking()
            .Include(y => y.MaNdNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            if (int.TryParse(status.Trim(), out var stInt))
                query = query.Where(y => y.TrangThai == stInt);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLowerInvariant();
            query = query.Where(y =>
                y.MaNd.ToLower().Contains(kw)
                || y.MaNdNavigation.Ten.ToLower().Contains(kw)
                || (y.MaNdNavigation.HoLot != null && y.MaNdNavigation.HoLot.ToLower().Contains(kw))
                || y.SoTaiKhoan.ToLower().Contains(kw)
                || y.LoaiThanhToan.ToLower().Contains(kw)
                || (y.GhiChu != null && y.GhiChu.ToLower().Contains(kw)));
        }

        var total = await query.CountAsync();
        var isAsc = string.Equals(order, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sort?.ToLowerInvariant()) switch
        {
            "sotien" => isAsc ? query.OrderBy(y => y.SoTien) : query.OrderByDescending(y => y.SoTien),
            "trangthai" => isAsc ? query.OrderBy(y => y.TrangThai) : query.OrderByDescending(y => y.TrangThai),
            "mand" => isAsc ? query.OrderBy(y => y.MaNd) : query.OrderByDescending(y => y.MaNd),
            _ => isAsc ? query.OrderBy(y => y.ThoiGian) : query.OrderByDescending(y => y.ThoiGian)
        };

        var items = await query.Skip(offset).Take(limit).ToListAsync();

        var rows = items.Select(y => new
        {
            maNd = y.MaNd,
            hoTen = y.MaNdNavigation.HoTen,
            email = y.MaNdNavigation.Email,
            thoiGian = y.ThoiGian.ToString("dd/MM/yyyy HH:mm"),
            thoiGianIso = y.ThoiGian.ToString("O"),
            loaiThanhToan = y.LoaiThanhToan,
            soTaiKhoan = y.SoTaiKhoan,
            soTien = y.SoTien,
            soTienFormatted = NguoiDung.DinhDangTienTe(y.SoTien),
            trangThai = y.TrangThai,
            trangThaiText = y.TrangThai switch
            {
                1 => "Đã chuyển tiền",
                2 => "Từ chối & hoàn tiền",
                _ => "Chờ xử lý"
            },
            ghiChu = y.GhiChu ?? string.Empty
        }).ToList();

        return Json(new { total, rows });
    }

    /// <summary>
    /// Xác nhận đã chuyển khoản (approve = true) hoặc từ chối yêu cầu rút tiền (approve = false).
    /// Khi từ chối: tự động hoàn trả đúng số tiền về ViNguoiDung, ghi LichSuGiaoDich và gửi ThongBao cho người dùng.
    /// </summary>
    [RequirePermission(PermissionCodes.PaymentsApprove)]
    [HttpPost("setGiveMoney")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetGiveMoney([FromForm] GiveMoneyActionVM model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.MaNd) || string.IsNullOrWhiteSpace(model.ThoiGian))
            return BadRequest(new { success = false, message = "Thiếu thông tin yêu cầu rút tiền cần xử lý." });

        if (!DateTime.TryParse(model.ThoiGian.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var reqTime))
            return BadRequest(new { success = false, message = "Định dạng thời gian yêu cầu không hợp lệ." });

        var targetId = model.MaNd.Trim();

        var yeuCau = await _context.YeuCauThanhToans
            .Include(y => y.MaNdNavigation)
                .ThenInclude(u => u.ViNguoiDung)
            .FirstOrDefaultAsync(y => y.MaNd == targetId && y.ThoiGian == reqTime);

        // Fallback đối chiếu trong phạm vi < 1ms nếu client serialize làm tròn ticks
        if (yeuCau == null)
        {
            var candidates = await _context.YeuCauThanhToans
                .Include(y => y.MaNdNavigation)
                    .ThenInclude(u => u.ViNguoiDung)
                .Where(y => y.MaNd == targetId)
                .ToListAsync();

            yeuCau = candidates.FirstOrDefault(y => Math.Abs((y.ThoiGian - reqTime).TotalMilliseconds) < 1);
        }

        if (yeuCau == null)
            return NotFound(new { success = false, message = "Không tìm thấy yêu cầu rút tiền tương ứng." });

        // Chống xử lý trùng lặp (đặc biệt chống hoàn tiền 2 lần)
        if (yeuCau.TrangThai != 0)
            return BadRequest(new { success = false, message = "Yêu cầu rút tiền này đã được xử lý trước đó." });

        var now = DateTime.Now;
        var maTb = await _context.SinhMaThongBaoMoiAsync();
        decimal? newBalance = yeuCau.MaNdNavigation.ViNguoiDung?.SoDu;

        if (model.Approve)
        {
            yeuCau.TrangThai = 1;
            if (!string.IsNullOrWhiteSpace(model.GhiChu))
                yeuCau.GhiChu = model.GhiChu.Trim();

            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = targetId,
                ThoiGian = now,
                LoaiTb = "WITHDRAW",
                TieuDe = "Rút tiền thành công",
                NoiDung = $"Quản trị viên đã chuyển {NguoiDung.DinhDangTienTe(yeuCau.SoTien)} về tài khoản {yeuCau.LoaiThanhToan} ({yeuCau.SoTaiKhoan}).",
                TrangThai = false,
                LienKet = "/user/manage/Index"
            });
        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(model.GhiChu)
                ? "Thông tin nhận tiền không hợp lệ hoặc chưa đạt điều kiện rút."
                : model.GhiChu.Trim();

            yeuCau.TrangThai = 2;
            yeuCau.GhiChu = reason;

            // Đảm bảo có bản ghi Ví người dùng để hoàn tiền
            var vi = yeuCau.MaNdNavigation.ViNguoiDung;
            if (vi == null)
            {
                vi = new ViNguoiDung
                {
                    MaNd = targetId,
                    SoDu = 0m,
                    NgayMo = now,
                    TrangThai = true
                };
                _context.ViNguoiDungs.Add(vi);
            }

            // Tránh đụng khóa chính kép (Ma_ND, Thoi_Gian) trong LichSuGiaoDich
            var txTime = now;
            while (await _context.LichSuGiaoDichs.AnyAsync(l => l.MaNd == targetId && l.ThoiGian == txTime))
            {
                txTime = txTime.AddMilliseconds(1);
            }

            // Tự động hoàn đúng số tiền đã tạm giữ về ViNguoiDung và ghi LichSuGiaoDich (CLAUDE.md #6.1.2)
            var reqTimeLabel = yeuCau.ThoiGian.ToString("MM/dd/yyyy h:mm tt", CultureInfo.InvariantCulture);
            var refundTx = vi.CongTien(
                yeuCau.SoTien,
                $"Hoàn tiền do yêu cầu lúc {reqTimeLabel} bị từ chối",
                txTime);
            _context.LichSuGiaoDichs.Add(refundTx);
            newBalance = vi.SoDu;

            _context.ThongBaos.Add(new ThongBao
            {
                MaTb = maTb,
                MaNd = targetId,
                ThoiGian = now,
                LoaiTb = "WITHDRAW",
                TieuDe = "Từ chối rút tiền",
                NoiDung = $"Yêu cầu rút {NguoiDung.DinhDangTienTe(yeuCau.SoTien)} lúc {reqTimeLabel} bị từ chối ({reason}). Số tiền đã được hoàn lại vào ví của bạn.",
                TrangThai = false,
                LienKet = "/user/manage/Index"
            });
        }

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            maNd = targetId,
            trangThai = yeuCau.TrangThai,
            refunded = !model.Approve,
            soDuMoi = newBalance,
            message = model.Approve
                ? $"Đã xác nhận chuyển {NguoiDung.DinhDangTienTe(yeuCau.SoTien)} cho {yeuCau.MaNdNavigation.HoTen}."
                : $"Đã từ chối yêu cầu rút tiền và tự động hoàn {NguoiDung.DinhDangTienTe(yeuCau.SoTien)} về ví {yeuCau.MaNdNavigation.HoTen}."
        });
    }
}
