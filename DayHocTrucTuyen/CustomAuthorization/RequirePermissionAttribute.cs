using Microsoft.AspNetCore.Authorization;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Attribute rút gọn thay cho [Authorize(Policy = PermissionCodes.Xxx)],
/// giúp khai báo phân quyền theo Permission ngắn gọn và rõ nghĩa trên Controller/Action.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public string Permission { get; }

    public RequirePermissionAttribute(string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        Permission = permission.Trim();
        Policy = Permission;
    }
}
