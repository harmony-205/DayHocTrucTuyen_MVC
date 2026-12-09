using DayHocTrucTuyen.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DayHocTrucTuyen.Services;

/// <summary>
/// Cài đặt IPermissionService đọc quyền động từ bảng Permission &amp; VaiTroQuyen kèm IMemoryCache.
/// Hỗ trợ kiểm tra trạng thái hoạt động (Trang_Thai) của người dùng và thu hồi cache ngay khi đổi vai trò/quyền.
/// </summary>
public sealed class PermissionService : IPermissionService
{
    private const string CacheVersionKey = "rbac:cache:version";
    private static readonly TimeSpan RoleCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RoleSlidingExpiration = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan UserCacheDuration = TimeSpan.FromSeconds(60);
    private static readonly IReadOnlySet<string> EmptyPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private readonly DayHocTrucTuyenContext _context;
    private readonly IMemoryCache _cache;

    private sealed record UserAccessSnapshot(bool Exists, bool TrangThai, string? MaLoai);

    public PermissionService(DayHocTrucTuyenContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> UserHasPermissionAsync(
        string? maNd,
        string permissionCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(maNd) || string.IsNullOrWhiteSpace(permissionCode))
            return false;

        var permissions = await GetPermissionsForUserAsync(maNd, cancellationToken);
        return permissions.Contains(permissionCode.Trim());
    }

    public async Task<IReadOnlySet<string>> GetPermissionsForUserAsync(
        string? maNd,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(maNd))
            return EmptyPermissions;

        var normalizedMaNd = maNd.Trim();
        var userKey = BuildUserCacheKey(normalizedMaNd);

        if (!_cache.TryGetValue(userKey, out UserAccessSnapshot? snapshot) || snapshot == null)
        {
            var userInfo = await _context.NguoiDungs
                .AsNoTracking()
                .Where(u => u.MaNd == normalizedMaNd)
                .Select(u => new { u.TrangThai, u.MaLoai })
                .FirstOrDefaultAsync(cancellationToken);

            snapshot = userInfo == null
                ? new UserAccessSnapshot(false, false, null)
                : new UserAccessSnapshot(true, userInfo.TrangThai, userInfo.MaLoai);

            _cache.Set(userKey, snapshot, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = UserCacheDuration
            });
        }

        // Tài khoản không tồn tại hoặc đã bị Admin khóa (Trang_Thai == false) -> không cấp bất kỳ quyền nào
        if (!snapshot.Exists || !snapshot.TrangThai || string.IsNullOrWhiteSpace(snapshot.MaLoai))
            return EmptyPermissions;

        return await GetPermissionsForRoleAsync(snapshot.MaLoai, cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetPermissionsForRoleAsync(
        string maLoai,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(maLoai))
            return EmptyPermissions;

        var normalizedMaLoai = maLoai.Trim();
        var roleKey = BuildRoleCacheKey(normalizedMaLoai);

        if (_cache.TryGetValue(roleKey, out HashSet<string>? cachedPermissions) && cachedPermissions != null)
            return cachedPermissions;

        var codes = await _context.VaiTroQuyens
            .AsNoTracking()
            .Where(vq => vq.MaLoai == normalizedMaLoai)
            .Select(vq => vq.Permission.Code)
            .ToListAsync(cancellationToken);

        var permissionSet = new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);

        _cache.Set(roleKey, permissionSet, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = RoleCacheDuration,
            SlidingExpiration = RoleSlidingExpiration
        });

        return permissionSet;
    }

    public void InvalidateRoleCache(string maLoai)
    {
        if (string.IsNullOrWhiteSpace(maLoai))
            return;

        _cache.Remove(BuildRoleCacheKey(maLoai.Trim()));
    }

    public void InvalidateUserCache(string maNd)
    {
        if (string.IsNullOrWhiteSpace(maNd))
            return;

        _cache.Remove(BuildUserCacheKey(maNd.Trim()));
    }

    public void InvalidateAllCache()
    {
        var nextVersion = GetCacheVersion() + 1;
        _cache.Set(CacheVersionKey, nextVersion);
    }

    private int GetCacheVersion()
    {
        if (_cache.TryGetValue(CacheVersionKey, out int version) && version > 0)
            return version;

        _cache.Set(CacheVersionKey, 1);
        return 1;
    }

    private string BuildRoleCacheKey(string maLoai) => $"rbac:v{GetCacheVersion()}:role:{maLoai.ToUpperInvariant()}";

    private string BuildUserCacheKey(string maNd) => $"rbac:v{GetCacheVersion()}:user:{maNd.ToUpperInvariant()}";
}
