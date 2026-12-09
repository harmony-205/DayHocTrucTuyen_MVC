using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Trình xử lý phân quyền tùy biến kế thừa AuthorizationHandler&lt;RolesAuthorizationRequirement&gt;.
/// Đối chiếu trực tiếp trạng thái tài khoản (Trang_Thai) và vai trò (Ma_Loai / Ten_Loai) trong CSDL
/// mỗi khi Controller/Action sử dụng [Authorize(Roles = "...")].
/// </summary>
public class RolesAuthorizationHandler : AuthorizationHandler<RolesAuthorizationRequirement>
{
    private readonly DayHocTrucTuyenContext _context;

    public RolesAuthorizationHandler(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RolesAuthorizationRequirement requirement)
    {
        if (context.User?.Identity == null || !context.User.Identity.IsAuthenticated)
        {
            context.Fail();
            return;
        }

        var maNd = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = context.User.FindFirstValue(ClaimTypes.Email);

        NguoiDung? nguoiDung = null;
        if (!string.IsNullOrWhiteSpace(maNd))
        {
            nguoiDung = await _context.NguoiDungs
                .AsNoTracking()
                .Include(u => u.MaLoaiNavigation)
                .FirstOrDefaultAsync(u => u.MaNd == maNd);
        }
        else if (!string.IsNullOrWhiteSpace(email))
        {
            nguoiDung = await _context.NguoiDungs
                .AsNoTracking()
                .Include(u => u.MaLoaiNavigation)
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        // Chặn ngay nếu tài khoản không tồn tại hoặc đã bị Admin khóa (Trang_Thai == false)
        if (nguoiDung == null || !nguoiDung.TrangThai)
        {
            context.Fail();
            return;
        }

        if (requirement.AllowedRoles == null || !requirement.AllowedRoles.Any())
        {
            context.Succeed(requirement);
            return;
        }

        bool duQuyen = requirement.AllowedRoles.Any(requiredRole =>
            RoleCodes.MatchesRole(nguoiDung.MaLoai, nguoiDung.MaLoaiNavigation?.TenLoai, requiredRole));

        if (duQuyen)
        {
            context.Succeed(requirement);
        }
        else
        {
            context.Fail();
        }
    }
}
