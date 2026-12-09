namespace DayHocTrucTuyen.Services;

/// <summary>
/// Dịch vụ tra cứu và kiểm tra quyền hạn RBAC động từ CSDL có tích hợp IMemoryCache.
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Kiểm tra người dùng <paramref name="maNd"/> còn hoạt động và có quyền <paramref name="permissionCode"/> hay không.
    /// </summary>
    Task<bool> UserHasPermissionAsync(string? maNd, string permissionCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy tập hợp toàn bộ mã quyền hiện hành của người dùng (trả về rỗng nếu tài khoản không tồn tại hoặc đã bị khóa).
    /// </summary>
    Task<IReadOnlySet<string>> GetPermissionsForUserAsync(string? maNd, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy tập hợp toàn bộ mã quyền của một vai trò (<paramref name="maLoai"/>) từ cache hoặc CSDL.
    /// </summary>
    Task<IReadOnlySet<string>> GetPermissionsForRoleAsync(string maLoai, CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa cache phân quyền của một vai trò khi Admin thay đổi bảng VaiTroQuyen.
    /// </summary>
    void InvalidateRoleCache(string maLoai);

    /// <summary>
    /// Xóa cache trạng thái/vai trò của một người dùng khi Admin khóa tài khoản hoặc đổi vai trò.
    /// </summary>
    void InvalidateUserCache(string maNd);

    /// <summary>
    /// Làm mới toàn bộ cache RBAC trong bộ nhớ.
    /// </summary>
    void InvalidateAllCache();
}
