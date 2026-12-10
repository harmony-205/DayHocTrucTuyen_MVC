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
[RequirePermission(PermissionCodes.MessagesUse)]
[Route("user/mess")]
public class MessController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public MessController(DayHocTrucTuyenContext context)
    {
        _context = context;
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

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? to = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Challenge();

        var me = await _context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MaNd == currentUserId);
        if (me == null)
            return NotFound();

        var myMessages = await _context.TinNhans
            .AsNoTracking()
            .Where(m => m.NguoiGui == currentUserId || m.NguoiNhan == currentUserId)
            .OrderByDescending(m => m.ThoiGian)
            .ToListAsync();

        var peerIds = myMessages
            .Select(m => m.NguoiGui == currentUserId ? m.NguoiNhan : m.NguoiGui)
            .Distinct()
            .ToList();

        var allOtherUsers = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.MaLoaiNavigation)
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .Where(u => u.MaNd != currentUserId && u.TrangThai)
            .OrderBy(u => u.Ten)
            .ToListAsync();

        var userById = allOtherUsers.ToDictionary(u => u.MaNd, StringComparer.OrdinalIgnoreCase);

        var conversations = new List<ChatConversationItemVM>();
        foreach (var peerId in peerIds)
        {
            if (!userById.TryGetValue(peerId, out var peer))
                continue;

            var lastMsg = myMessages.FirstOrDefault(m =>
                (m.NguoiGui == currentUserId && m.NguoiNhan == peerId)
                || (m.NguoiGui == peerId && m.NguoiNhan == currentUserId));

            var unreadCount = myMessages.Count(m =>
                m.NguoiGui == peerId && m.NguoiNhan == currentUserId && !m.TrangThai);

            conversations.Add(new ChatConversationItemVM
            {
                PeerMaNd = peer.MaNd,
                HoTen = peer.HoTen,
                TenVaiTro = ResolveRoleName(peer),
                AvatarUrl = peer.LayUrlAvatar(),
                AvatarFrameCss = peer.LayKhungAvatarCssClass(),
                IsOnline = ChatHub.IsUserOnline(peer.MaNd),
                TinNhanCuoi = lastMsg?.NoiDung,
                ThoiGianCuoi = lastMsg?.ThoiGian,
                SoChuaXem = unreadCount
            });
        }

        string? selectedPeer = null;
        if (!string.IsNullOrWhiteSpace(to) && userById.TryGetValue(to.Trim(), out var targetPeer))
        {
            selectedPeer = targetPeer.MaNd;
            if (!conversations.Any(c => c.PeerMaNd.Equals(targetPeer.MaNd, StringComparison.OrdinalIgnoreCase)))
            {
                conversations.Insert(0, new ChatConversationItemVM
                {
                    PeerMaNd = targetPeer.MaNd,
                    HoTen = targetPeer.HoTen,
                    TenVaiTro = ResolveRoleName(targetPeer),
                    AvatarUrl = targetPeer.LayUrlAvatar(),
                    AvatarFrameCss = targetPeer.LayKhungAvatarCssClass(),
                    IsOnline = ChatHub.IsUserOnline(targetPeer.MaNd)
                });
            }
        }
        else if (conversations.Count > 0)
        {
            selectedPeer = conversations[0].PeerMaNd;
        }

        var vm = new ChatIndexVM
        {
            CurrentUserId = currentUserId,
            CurrentUserName = me.HoTen,
            CurrentUserAvatar = me.LayUrlAvatar(),
            SelectedPeerMaNd = selectedPeer,
            HoiThoai = conversations,
            DanhBa = allOtherUsers.Select(u => new ChatContactItemVM
            {
                MaNd = u.MaNd,
                HoTen = u.HoTen,
                TenVaiTro = ResolveRoleName(u),
                AvatarUrl = u.LayUrlAvatar(),
                IsOnline = ChatHub.IsUserOnline(u.MaNd)
            }).ToList()
        };

        ViewData["PageTitle"] = "Tin nhắn";
        return View("Index", vm);
    }

    /// <summary>
    /// Tải lịch sử đoạn hội thoại 1-1 với người dùng khác (hỗ trợ phân đoạn / lazy load) và đánh dấu đã xem.
    /// </summary>
    [HttpPost("getTinNhanTuUser")]
    [HttpGet("getTinNhanTuUser")]
    public async Task<IActionResult> GetTinNhanTuUser(string? peerMaNd = null, string? maNd = null, int offset = 0, int limit = 25)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var peerId = !string.IsNullOrWhiteSpace(peerMaNd) ? peerMaNd.Trim() : maNd?.Trim();
        if (string.IsNullOrWhiteSpace(peerId) || string.Equals(peerId, currentUserId, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Người nhận không hợp lệ." });

        var peer = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.MaLoaiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == peerId);

        if (peer == null)
            return NotFound(new { success = false, message = "Không tìm thấy người dùng." });

        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 100);

        // Đánh dấu đã xem các tin nhắn gửi từ peerId tới currentUserId
        var unreadFromPeer = await _context.TinNhans
            .Where(m => m.NguoiGui == peerId && m.NguoiNhan == currentUserId && !m.TrangThai)
            .ToListAsync();

        if (unreadFromPeer.Count > 0)
        {
            foreach (var m in unreadFromPeer)
                m.TrangThai = true;
            await _context.SaveChangesAsync();
        }

        var convoQuery = _context.TinNhans
            .AsNoTracking()
            .Where(m => (m.NguoiGui == currentUserId && m.NguoiNhan == peerId)
                     || (m.NguoiGui == peerId && m.NguoiNhan == currentUserId));

        var total = await convoQuery.CountAsync();
        var batch = await convoQuery
            .OrderByDescending(m => m.ThoiGian)
            .ThenByDescending(m => m.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        batch.Reverse(); // Trả về theo thứ tự thời gian tăng dần để hiển thị trong khung chat

        var unreadTotal = await _context.TinNhans.CountAsync(m => m.NguoiNhan == currentUserId && !m.TrangThai);

        return Json(new
        {
            success = true,
            peer = new
            {
                maNd = peer.MaNd,
                hoTen = peer.HoTen,
                tenVaiTro = ResolveRoleName(peer),
                avatarUrl = peer.LayUrlAvatar(),
                isOnline = ChatHub.IsUserOnline(peer.MaNd)
            },
            hasMore = offset + batch.Count < total,
            total,
            unreadTotal,
            messages = batch.Select(m => new
            {
                id = m.Id,
                nguoiGui = m.NguoiGui,
                nguoiNhan = m.NguoiNhan,
                isMine = m.NguoiGui == currentUserId,
                noiDung = m.NoiDung,
                thoiGian = m.ThoiGian.ToString("dd/MM/yyyy HH:mm"),
                trangThai = m.TrangThai
            })
        });
    }

    /// <summary>
    /// Lưu tin nhắn mới vào CSDL (TinNhan). Sau đó client đẩy real-time qua SignalR ChatHub.SendToUser.
    /// </summary>
    [HttpPost("sendNewTinNhan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendNewTinNhan(string? receiverMaNd = null, string? nguoiNhan = null, string? noiDung = null)
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var targetId = !string.IsNullOrWhiteSpace(receiverMaNd) ? receiverMaNd.Trim() : nguoiNhan?.Trim();
        if (string.IsNullOrWhiteSpace(targetId) || string.Equals(targetId, currentUserId, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Người nhận tin nhắn không hợp lệ." });

        var cleanContent = noiDung?.Trim();
        if (string.IsNullOrWhiteSpace(cleanContent))
            return BadRequest(new { success = false, message = "Nội dung tin nhắn không được để trống." });

        if (cleanContent.Length > 2000)
            return BadRequest(new { success = false, message = "Tin nhắn tối đa 2.000 ký tự." });

        var receiverExists = await _context.NguoiDungs.AnyAsync(u => u.MaNd == targetId && u.TrangThai);
        if (!receiverExists)
            return NotFound(new { success = false, message = "Không tìm thấy người nhận hoặc tài khoản đã bị khóa." });

        var msg = new TinNhan
        {
            NguoiGui = currentUserId,
            NguoiNhan = targetId,
            NoiDung = cleanContent,
            ThoiGian = DateTime.Now,
            TrangThai = false
        };

        _context.TinNhans.Add(msg);
        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = new
            {
                id = msg.Id,
                nguoiGui = msg.NguoiGui,
                nguoiNhan = msg.NguoiNhan,
                isMine = true,
                noiDung = msg.NoiDung,
                thoiGian = msg.ThoiGian.ToString("dd/MM/yyyy HH:mm"),
                trangThai = msg.TrangThai
            }
        });
    }

    [HttpGet("getAllTinChuaXem")]
    [HttpPost("getAllTinChuaXem")]
    public async Task<IActionResult> GetAllTinChuaXem()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var unread = await _context.TinNhans
            .AsNoTracking()
            .Where(m => m.NguoiNhan == currentUserId && !m.TrangThai)
            .GroupBy(m => m.NguoiGui)
            .Select(g => new { nguoiGui = g.Key, count = g.Count() })
            .ToListAsync();

        return Json(new
        {
            success = true,
            total = unread.Sum(x => x.count),
            bySender = unread
        });
    }

    [HttpGet("setXemTatCaTinNhan")]
    [HttpPost("setXemTatCaTinNhan")]
    public async Task<IActionResult> SetXemTatCaTinNhan()
    {
        var currentUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        var unread = await _context.TinNhans
            .Where(m => m.NguoiNhan == currentUserId && !m.TrangThai)
            .ToListAsync();

        foreach (var m in unread)
            m.TrangThai = true;

        if (unread.Count > 0)
            await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            updatedCount = unread.Count,
            unreadTotal = 0
        });
    }
}
