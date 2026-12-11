using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Courses;

namespace DayHocTrucTuyen.Services;

public sealed record ExamCommandResult<T>(
    bool Succeeded,
    T? Data = default,
    string? ErrorMessage = null,
    bool NotFound = false)
{
    public static ExamCommandResult<T> Ok(T data) => new(true, data);
    public static ExamCommandResult<T> Fail(string message) => new(false, default, message);
    public static ExamCommandResult<T> Missing(string? message = null) => new(false, default, message, NotFound: true);
}

public sealed record ExamStartResult(
    bool Succeeded,
    int LanThu = 0,
    bool Resumed = false,
    string? ErrorMessage = null)
{
    public static ExamStartResult Ok(int lanThu, bool resumed = false) => new(true, lanThu, resumed);
    public static ExamStartResult Fail(string message) => new(false, 0, false, message);
}

public sealed record ExamSaveAnswerResult(
    bool Succeeded,
    string NormalizedAnswer = "",
    int AnsweredCount = 0,
    int TotalQuestions = 0,
    bool Expired = false,
    bool NotFound = false,
    string? ErrorMessage = null);

public sealed record ExamSubmitResult(
    bool Succeeded,
    bool NotFound = false,
    double Score = 0,
    int CorrectCount = 0,
    int TotalQuestions = 0,
    bool CanReview = false,
    int LanThu = 0);

public sealed record ExamBanResult(
    bool Succeeded,
    bool Banned = false,
    string Message = "");

/// <summary>
/// Dịch vụ nghiệp vụ Phòng thi: quản lý đề/câu hỏi, khởi tạo &amp; nộp lượt thi,
/// lưu đáp án, chấm điểm tự động và cấm thi.
/// </summary>
public interface IExamService
{
    Task<PhongThi?> FindExamWithDetailsAsync(string maPhong, bool asNoTracking = false, CancellationToken cancellationToken = default);
    Task<List<PhongThi>> GetExamsByCourseAsync(string maLop, CancellationToken cancellationToken = default);
    Task<List<CauTraLoi>> GetUserAnswersForExamsAsync(string maNd, IReadOnlyCollection<string> maPhongs, CancellationToken cancellationToken = default);
    Task<List<CauTraLoi>> GetUserAnswersForExamAsync(string maNd, string maPhong, int? lanThu = null, CancellationToken cancellationToken = default);
    Task<List<CauTraLoi>> GetAllAnswersForExamAsync(string maPhong, CancellationToken cancellationToken = default);

    Task<ExamCommandResult<PhongThi>> CreateExamAsync(LopHoc lop, string actorMaNd, CreateExamInputVM input, CancellationToken cancellationToken = default);
    Task<ExamCommandResult<PhongThi>> EditExamAsync(PhongThi phong, EditExamInputVM input, CancellationToken cancellationToken = default);
    Task<ExamCommandResult<CauHoiThi>> CreateQuestionAsync(PhongThi phong, SaveQuestionInputVM input, CancellationToken cancellationToken = default);
    Task<ExamCommandResult<CauHoiThi>> EditQuestionAsync(PhongThi phong, SaveQuestionInputVM input, CancellationToken cancellationToken = default);
    Task<ExamCommandResult<bool>> DeleteQuestionAsync(PhongThi phong, int stt, CancellationToken cancellationToken = default);

    Task<ExamStartResult> StartOrResumeAttemptAsync(PhongThi phong, string maNd, string? matKhau, CancellationToken cancellationToken = default);
    Task FinalizeExpiredAttemptAsync(ThoiGianLamBai attempt, DateTime deadline, CancellationToken cancellationToken = default);
    Task<ExamSaveAnswerResult> SaveAnswerAsync(PhongThi phong, string maNd, SaveAnswerInputVM input, CancellationToken cancellationToken = default);
    Task<ExamSubmitResult> SubmitAttemptAsync(PhongThi phong, string maNd, int lanThu, CancellationToken cancellationToken = default);
    Task<ExamBanResult> ToggleStudentBanAsync(PhongThi phong, ToggleBanInputVM input, CancellationToken cancellationToken = default);

    DateTime CalculateAttemptDeadline(PhongThi phong, ThoiGianLamBai attempt);
    string ResolveQuestionText(SaveQuestionInputVM input);
    string XepLoaiDiem(double diem);
}
