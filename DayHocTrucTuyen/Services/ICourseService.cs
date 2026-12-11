using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;

namespace DayHocTrucTuyen.Services;

/// <summary>
/// Dịch vụ quản lý truy vấn lớp học, kiểm tra quyền sở hữu / ghi danh (Row-Level Security)
/// và tính toán nghiệp vụ khóa học.
/// </summary>
public interface ICourseService
{
    Task<LopHoc?> FindCourseAsync(string idOrAlias, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<NguoiDung?> FindUserByIdAsync(string maNd, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<ClassroomSidebarVM> BuildSidebarAsync(LopHoc lop, string maNd, bool laAdmin, CancellationToken cancellationToken = default);

    bool IsOwnerTeacher(LopHoc lop, string? maNd);
    bool IsEnrolledStudent(LopHoc lop, string? maNd);
    bool CanManageCourse(LopHoc lop, string? maNd);
    bool CanTakeExamInCourse(LopHoc lop, string? maNd);
    bool CanViewCourseExams(LopHoc lop, string? maNd, bool laAdmin);

    /// <summary>
    /// Tính phân chia doanh thu khóa học trả phí theo tỷ lệ 90% Giáo viên / 10% Hệ thống.
    /// </summary>
    (decimal GiaoVienNhan, decimal HeThongGiu) TinhChiaDoanhThu(decimal giaTien);
}
