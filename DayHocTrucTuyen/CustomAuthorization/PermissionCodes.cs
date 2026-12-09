using DayHocTrucTuyen.Models.Entities;

namespace DayHocTrucTuyen.CustomAuthorization;

/// <summary>
/// Mô tả một quyền hạn chuẩn theo quy ước "tainguyen.hanhdong".
/// </summary>
public sealed record PermissionDefinition(string Code, string GroupName, string Description);

/// <summary>
/// Danh mục hằng số mã quyền RBAC động dùng chung cho Seed Data, Policy và Controller/Action.
/// </summary>
public static class PermissionCodes
{
    public const string PolicyPrefix = "permission:";

    // Nhóm quản trị người dùng (users)
    public const string UsersView = "users.view";
    public const string UsersManage = "users.manage";
    public const string UsersApprove = "users.approve";

    // Nhóm khóa học / lớp học (courses)
    public const string CoursesView = "courses.view";
    public const string CoursesCreate = "courses.create";
    public const string CoursesEdit = "courses.edit";
    public const string CoursesDelete = "courses.delete";
    public const string CoursesManage = "courses.manage";

    // Nhóm bài đăng & tương tác lớp học (posts)
    public const string PostsCreate = "posts.create";
    public const string PostsManage = "posts.manage";

    // Nhóm phòng thi & kiểm tra (exams)
    public const string ExamsTake = "exams.take";
    public const string ExamsManage = "exams.manage";

    // Nhóm điểm số & kết quả thi (grades)
    public const string GradesView = "grades.view";
    public const string GradesEdit = "grades.edit";

    // Nhóm ví điện tử & thanh toán (payments)
    public const string PaymentsUse = "payments.use";
    public const string PaymentsApprove = "payments.approve";

    // Nhóm báo cáo vi phạm (reports)
    public const string ReportsCreate = "reports.create";
    public const string ReportsManage = "reports.manage";

    // Nhóm tin nhắn & thông báo (messages)
    public const string MessagesUse = "messages.use";

    // Nhóm cấu hình hệ thống & phân quyền (system)
    public const string SystemConfig = "system.config";

    public static IReadOnlyList<PermissionDefinition> All { get; } = new[]
    {
        new PermissionDefinition(UsersView, "users", "Xem danh sách và hồ sơ người dùng"),
        new PermissionDefinition(UsersManage, "users", "Quản lý người dùng (tạo, khóa/mở khóa, phân vai trò)"),
        new PermissionDefinition(UsersApprove, "users", "Phê duyệt đơn đăng ký trở thành Giáo viên"),

        new PermissionDefinition(CoursesView, "courses", "Xem danh sách và tham gia lớp học trực tuyến"),
        new PermissionDefinition(CoursesCreate, "courses", "Tạo mới lớp học trực tuyến"),
        new PermissionDefinition(CoursesEdit, "courses", "Chỉnh sửa lớp học và quản lý học sinh trong lớp"),
        new PermissionDefinition(CoursesDelete, "courses", "Xóa hoặc đóng lớp học"),
        new PermissionDefinition(CoursesManage, "courses", "Quản trị toàn bộ lớp học trên hệ thống"),

        new PermissionDefinition(PostsCreate, "posts", "Đăng bài viết, bình luận và thả cảm xúc trong lớp học"),
        new PermissionDefinition(PostsManage, "posts", "Ghim, kiểm duyệt hoặc xóa bài đăng trong lớp học"),

        new PermissionDefinition(ExamsTake, "exams", "Tham gia làm bài thi trắc nghiệm trực tuyến"),
        new PermissionDefinition(ExamsManage, "exams", "Tạo, chỉnh sửa phòng thi, ngân hàng câu hỏi và cấm thi"),

        new PermissionDefinition(GradesView, "grades", "Xem điểm và kết quả bài thi (kết hợp kiểm tra sở hữu bản ghi)"),
        new PermissionDefinition(GradesEdit, "grades", "Quản lý, thống kê và xuất bảng điểm lớp học"),

        new PermissionDefinition(PaymentsUse, "payments", "Sử dụng ví cá nhân, nạp tiền, mua khóa học, nâng cấp gói và rút tiền"),
        new PermissionDefinition(PaymentsApprove, "payments", "Phê duyệt hoặc từ chối yêu cầu rút tiền của người dùng"),

        new PermissionDefinition(ReportsCreate, "reports", "Gửi báo cáo vi phạm lớp học hoặc nội dung"),
        new PermissionDefinition(ReportsManage, "reports", "Xem và xử lý các báo cáo vi phạm trong hệ thống"),

        new PermissionDefinition(MessagesUse, "messages", "Nhắn tin trực tuyến và nhận thông báo hệ thống"),

        new PermissionDefinition(SystemConfig, "system", "Cấu hình hệ thống và quản trị ma trận phân quyền RBAC")
    };

    /// <summary>
    /// Ma trận phân quyền khởi tạo theo nguyên tắc Least Privilege (Đặc quyền tối thiểu) và Explicit over Implicit.
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> DefaultRolePermissions { get; } =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleCodes.Admin] = All.Select(p => p.Code).ToArray(),

            [RoleCodes.GiaoVien] = new[]
            {
                CoursesView,
                CoursesCreate,
                CoursesEdit,
                CoursesDelete,
                PostsCreate,
                PostsManage,
                ExamsTake,
                ExamsManage,
                GradesView,
                GradesEdit,
                PaymentsUse,
                ReportsCreate,
                MessagesUse
            },

            [RoleCodes.HocSinh] = new[]
            {
                CoursesView,
                PostsCreate,
                ExamsTake,
                GradesView,
                PaymentsUse,
                ReportsCreate,
                MessagesUse
            }
        };
}
