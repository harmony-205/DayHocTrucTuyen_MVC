namespace DayHocTrucTuyen.Models.Entities;

/// <summary>
/// Bảng trung gian n-n liên kết Vai trò (LoaiND) với Quyền hạn (Permission).
/// Khóa chính kép: (Ma_Loai, Permission_Id).
/// </summary>
public partial class VaiTroQuyen
{
    public string MaLoai { get; set; } = null!;

    public int PermissionId { get; set; }

    public virtual LoaiNd MaLoaiNavigation { get; set; } = null!;

    public virtual Permission Permission { get; set; } = null!;
}
