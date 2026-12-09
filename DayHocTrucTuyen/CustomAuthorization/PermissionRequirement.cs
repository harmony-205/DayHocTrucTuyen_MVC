using Microsoft.AspNetCore.Authorization;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Yêu cầu phân quyền theo mã Permission cụ thể (theo chuẩn tainguyen.hanhdong).
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public PermissionRequirement(string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        Permission = permission.Trim();
    }
}
