using System.Security.Claims;
using DayHocTrucTuyen.Services;
using Microsoft.AspNetCore.Authorization;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Custom Authorization Handler kiểm tra Permission động từ CSDL (qua IPermissionService có cache).
/// Hoạt động song song và hoàn toàn tương thích với RolesAuthorizationHandler.
/// </summary>
public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IPermissionService _permissionService;

    public PermissionHandler(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User?.Identity == null || !context.User.Identity.IsAuthenticated)
            return;

        var maNd = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maNd))
            return;

        var hasPermission = await _permissionService.UserHasPermissionAsync(maNd, requirement.Permission);
        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
