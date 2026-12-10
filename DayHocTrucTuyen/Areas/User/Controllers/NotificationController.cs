using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Areas.User.Controllers;

[Area("User")]
[Authorize]
[Route("user/notification")]
public class NotificationController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public NotificationController(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    private string? GetCurrentUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>
    /// Màn 14: Danh sách toàn bộ thông báo cá nhân của người dùng hiện tại.
    /// </summary>
    [HttpGet("")]
    [HttpGet("Detail")]
    public async Task<IActionResult> Detail()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var items = await _context.ThongBaos
            .AsNoTracking()
            .Where(t => t.MaNd == currentUserId)
            .OrderByDescending(t => t.ThoiGian)
            .Take(100)
            .ToListAsync();

        var now = DateTime.Now;
        var vm = new NotificationDetailVM
        {
            TongSoThongBao = items.Count,
            SoChuaDoc = items.Count(t => !t.TrangThai),
            DanhSach = items.Select(t =>
            {
                var (icon, badgeCss) = ResolveNotificationVisual(t.LoaiTb);
                return new NotificationItemVM
                {
                    MaTb = t.MaTb,
                    LoaiTb = t.LoaiTb,
                    TieuDe = t.TieuDe,
                    NoiDung = t.NoiDung,
                    ThoiGian = t.ThoiGian,
                    ThoiGianTuongDoi = FormatRelativeTime(t.ThoiGian, now),
                    DaXem = t.TrangThai,
                    LienKet = string.IsNullOrWhiteSpace(t.LienKet) ? "/user/notification/Detail" : t.LienKet,
                    IconClass = icon,
                    BadgeColorClass = badgeCss
                };
            }).ToList()
        };

        ViewData["PageTitle"] = "Thông báo";
        return View("Detail", vm);
    }

    [HttpPost("setDaXemThongBao")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDaXemThongBao(string? maTb)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(maTb))
            return BadRequest(new { success = false, message = "Thiếu mã thông báo." });

        var trimmed = maTb.Trim();
        // Row-level Security: chỉ đánh dấu thông báo thuộc về chính currentUserId
        var matched = await _context.ThongBaos
            .Where(t => t.MaNd == currentUserId && t.MaTb == trimmed)
            .ToListAsync();

        if (matched.Count == 0)
            return NotFound(new { success = false, message = "Không tìm thấy thông báo." });

        foreach (var item in matched)
            item.TrangThai = true;

        await _context.SaveChangesAsync();

        var unreadCount = await _context.ThongBaos.CountAsync(t => t.MaNd == currentUserId && !t.TrangThai);
        return Json(new { success = true, unreadCount });
    }

    [HttpPost("setXemTatCaThongBao")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetXemTatCaThongBao()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var unread = await _context.ThongBaos
            .Where(t => t.MaNd == currentUserId && !t.TrangThai)
            .ToListAsync();

        foreach (var item in unread)
            item.TrangThai = true;

        if (unread.Count > 0)
            await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            updatedCount = unread.Count,
            unreadCount = 0,
            message = "Đã đánh dấu tất cả thông báo là đã đọc."
        });
    }

    private static (string Icon, string BadgeCss) ResolveNotificationVisual(string? loaiTb) =>
        (loaiTb ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "EXAM" => ("bi-journal-check", "bg-primary-subtle text-primary"),
            "POST" => ("bi-file-earmark-text-fill", "bg-info-subtle text-info"),
            "DEPOSIT" or "GIFT" => ("bi-cash-stack", "bg-success-subtle text-success"),
            "WITHDRAW" => ("bi-bank", "bg-warning-subtle text-warning"),
            "UPGRADE" => ("bi-gem", "bg-warning-subtle text-dark"),
            "ADMIN" or "WARNING" => ("bi-shield-exclamation", "bg-danger-subtle text-danger"),
            _ => ("bi-bell-fill", "bg-secondary-subtle text-secondary")
        };

    public static string FormatRelativeTime(DateTime time, DateTime now)
    {
        var diff = now - time;
        if (diff.TotalSeconds < 60) return "Vừa xong";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} phút trước";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} giờ trước";
        if (diff.TotalDays < 30) return $"{(int)diff.TotalDays} ngày trước";
        return time.ToString("dd/MM/yyyy HH:mm");
    }
}
