using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Policy Provider hỗ trợ Permission động: ưu tiên các Policy đã đăng ký tĩnh trong Program.cs,
/// đồng thời tự sinh AuthorizationPolicy cho mọi mã quyền mới dạng "tainguyen.hanhdong" hoặc "permission:{code}"
/// được thêm trực tiếp trong CSDL mà không cần build lại ứng dụng.
/// </summary>
public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        // 1. Ưu tiên tìm các Policy đã đăng ký tường minh trong Program.cs
        var existingPolicy = await base.GetPolicyAsync(policyName);
        if (existingPolicy != null)
            return existingPolicy;

        if (string.IsNullOrWhiteSpace(policyName))
            return null;

        // 2. Tự động nhận diện Policy theo tiền tố "permission:" hoặc quy ước "tainguyen.hanhdong"
        string? permissionCode = null;
        if (policyName.StartsWith(PermissionCodes.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            permissionCode = policyName[PermissionCodes.PolicyPrefix.Length..].Trim();
        }
        else if (IsDynamicPermissionFormat(policyName))
        {
            permissionCode = policyName.Trim();
        }

        if (string.IsNullOrWhiteSpace(permissionCode))
            return null;

        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permissionCode))
            .Build();
    }

    private static bool IsDynamicPermissionFormat(string policyName)
    {
        var trimmed = policyName.Trim();
        var dotIndex = trimmed.IndexOf('.');
        return dotIndex > 0
            && dotIndex < trimmed.Length - 1
            && !trimmed.Contains(' ');
    }
}
