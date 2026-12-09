namespace DayHocTrucTuyen.Models.Entities;

/// <summary>
/// Bảng lưu danh mục quyền hạn động theo chuẩn đặt tên "tainguyen.hanhdong"
/// (VD: users.manage, courses.create, courses.edit, exams.manage, grades.view, payments.approve, reports.manage).
/// </summary>
public partial class Permission
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string? Description { get; set; }

    public string GroupName { get; set; } = null!;

    public virtual ICollection<VaiTroQuyen> VaiTroQuyens { get; set; } = new List<VaiTroQuyen>();
}
