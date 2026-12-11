using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayHocTrucTuyen.Areas.Courses.Controllers;

[Area("Courses")]
[Authorize]
public class ExamController : Controller
{
    private readonly IExamService _examService;
    private readonly ICourseService _courseService;
    private readonly IDateTimeProvider _clock;

    public ExamController(
        IExamService examService,
        ICourseService courseService,
        IDateTimeProvider clock)
    {
        _examService = examService;
        _courseService = courseService;
        _clock = clock;
    }

    private string? GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAjaxRequest()
    {
        if (Request?.Headers == null)
            return false;

        return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers.Accept.Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase));
    }

    // ==================== 1. DANH SÁCH PHÒNG THI TRONG LỚP ====================

    [HttpGet("/courses/exam/List/{id}")]
    [Authorize(Policy = PermissionCodes.CoursesView)]
    public async Task<IActionResult> List(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var currentUser = await _courseService.FindUserByIdAsync(maNd, asNoTracking: true);
        if (currentUser == null)
            return Challenge();

        var lop = await _courseService.FindCourseAsync(id, asNoTracking: true);
        if (lop == null)
            return NotFound();

        var laChuLop = _courseService.IsOwnerTeacher(lop, maNd);
        var laHocVien = _courseService.IsEnrolledStudent(lop, maNd);

        // Row-Level Security: Chỉ Chủ lớp, Học viên đã tham gia lớp hoặc Admin mới xem được danh sách phòng thi
        if (!_courseService.CanViewCourseExams(lop, maNd, currentUser.LaAdmin))
            return Forbid();

        var exams = await _examService.GetExamsByCourseAsync(lop.MaLop);
        var examIds = exams.Select(e => e.MaPhong).ToList();
        var myAnswers = await _examService.GetUserAnswersForExamsAsync(maNd, examIds);

        var now = _clock.Now;
        var items = exams.Select(p =>
        {
            var myAttempts = p.ThoiGianLamBais
                .Where(t => string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.LanThu)
                .ToList();

            var openAttempt = myAttempts.FirstOrDefault(t =>
                !t.KetThuc.HasValue && now < _examService.CalculateAttemptDeadline(p, t));

            var submittedAttempts = myAttempts.Where(t =>
                t.KetThuc.HasValue || now >= _examService.CalculateAttemptDeadline(p, t)).ToList();

            var banRecord = p.BiCamThis.FirstOrDefault(b => string.Equals(b.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
            var answersForExam = myAnswers.Where(a => a.MaPhong == p.MaPhong).ToList();

            double? bestScore = submittedAttempts.Count > 0
                ? submittedAttempts.Max(a => p.TinhDiemLanThi(maNd, a.LanThu, answersForExam))
                : null;

            return new ExamSummaryItemVM
            {
                MaPhong = p.MaPhong,
                TenPhong = p.TenPhong,
                NgayTao = p.NgayTao,
                NgayMo = p.NgayMo,
                NgayDong = p.NgayDong,
                ThoiLuong = p.ThoiLuong,
                LuotThi = p.LuotThi,
                XemLai = p.XemLai,
                CoMatKhau = p.CoMatKhau,
                SoCauHoi = p.CauHoiThis.Count,
                SoLuotNopBai = p.ThoiGianLamBais.Count(t => t.KetThuc.HasValue),
                DangMo = p.DangTrongThoiGianMo(now),
                ChuaMo = now < p.NgayMo,
                DaDong = now > p.NgayDong,
                BiCamThi = banRecord != null,
                LyDoCamThi = banRecord?.LyDo,
                SoLuotDaLam = myAttempts.Count,
                SoLuotConLai = p.SoLuotConLai(maNd),
                CoLuotDangLam = openAttempt != null,
                LanDangLam = openAttempt?.LanThu,
                DiemCaoNhat = bestScore,
                LanThiGanNhatDaNop = submittedAttempts.FirstOrDefault()?.LanThu
            };
        }).ToList();

        var vm = new ExamListVM
        {
            LopHoc = lop,
            LaChuLop = laChuLop,
            LaHocVien = laHocVien,
            LaAdmin = currentUser.LaAdmin,
            DanhSachPhongThi = items,
            Sidebar = await _courseService.BuildSidebarAsync(lop, maNd, currentUser.LaAdmin)
        };

        return View("List", vm);
    }

    // ==================== 2. QUẢN LÝ PHÒNG THI & NGÂN HÀNG CÂU HỎI (CHỈ CHỦ LỚP — RBAC exams.manage) ====================

    [HttpGet("/courses/exam/Manage/{id}")]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> Manage(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(id, asNoTracking: true);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được quản lý đề thi (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var questions = phong.CauHoiThis
            .OrderBy(q => q.Stt)
            .Select(q =>
            {
                var (stem, options) = ExamQuestionParser.Parse(q.CauHoi);
                return new ExamQuestionManageItemVM
                {
                    Stt = q.Stt,
                    MaPhong = q.MaPhong,
                    RawCauHoi = q.CauHoi,
                    Stem = stem,
                    Options = options,
                    DapAn = CauHoiThi.ChuanHoaDapAn(q.DapAn),
                    LoiGiai = q.LoiGiai
                };
            })
            .ToList();

        var vm = new ExamManageVM
        {
            LopHoc = phong.MaLopNavigation,
            PhongThi = phong,
            DanhSachCauHoi = questions,
            TongLuotDaThi = phong.ThoiGianLamBais.Count,
            SoHocVienBiCam = phong.BiCamThis.Count,
            Sidebar = await _courseService.BuildSidebarAsync(phong.MaLopNavigation, maNd, User.IsInRole(RoleCodes.RoleNameAdmin))
        };

        return View("Manage", vm);
    }

    [HttpPost("/courses/exam/createExam")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> CreateExam([FromForm] CreateExamInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var lop = await _courseService.FindCourseAsync(input.MaLop, asNoTracking: false);
        if (lop == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được tạo phòng thi trong lớp này (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(lop, maNd))
            return Forbid();

        var listUrl = $"/courses/exam/List/{lop.MaLop}";
        var result = await _examService.CreateExamAsync(lop, maNd, input);
        if (!result.Succeeded || result.Data == null)
            return ReturnError(result.ErrorMessage ?? "Không thể tạo phòng thi.", listUrl);

        var maPhong = result.Data.MaPhong;
        var manageUrl = $"/courses/exam/Manage/{maPhong}";
        if (IsAjaxRequest())
            return Json(new { success = true, maPhong, redirectUrl = manageUrl, message = "Tạo phòng thi mới thành công!" });

        TempData["ExamSuccess"] = "Đã tạo phòng thi mới thành công! Hãy thêm câu hỏi cho đề thi.";
        return Redirect(manageUrl);
    }

    [HttpPost("/courses/exam/editExam")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> EditExam([FromForm] EditExamInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được sửa cấu hình phòng thi (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var manageUrl = $"/courses/exam/Manage/{phong.MaPhong}";
        var result = await _examService.EditExamAsync(phong, input);
        if (!result.Succeeded)
            return ReturnError(result.ErrorMessage ?? "Không thể cập nhật phòng thi.", manageUrl);

        if (IsAjaxRequest())
            return Json(new { success = true, message = "Đã cập nhật cấu hình phòng thi!" });

        TempData["ExamSuccess"] = "Đã cập nhật cấu hình phòng thi thành công!";
        return Redirect(manageUrl);
    }

    // ==================== 3. NGÂN HÀNG CÂU HỎI (createQuest / editQuest / getQuestEdit / deleteQuest) ====================

    [HttpPost("/courses/exam/createQuest")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> CreateQuest([FromForm] SaveQuestionInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được thêm câu hỏi (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var manageUrl = $"/courses/exam/Manage/{phong.MaPhong}";
        var result = await _examService.CreateQuestionAsync(phong, input);
        if (!result.Succeeded || result.Data == null)
            return ReturnError(result.ErrorMessage ?? "Không thể thêm câu hỏi.", manageUrl);

        if (IsAjaxRequest())
            return Json(new { success = true, stt = result.Data.Stt, dapAn = result.Data.DapAn, message = $"Đã thêm câu hỏi số {result.Data.Stt}!" });

        TempData["ExamSuccess"] = $"Đã thêm câu hỏi số {result.Data.Stt} vào đề thi!";
        return Redirect(manageUrl);
    }

    [HttpPost("/courses/exam/editQuest")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> EditQuest([FromForm] SaveQuestionInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được sửa câu hỏi (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var manageUrl = $"/courses/exam/Manage/{phong.MaPhong}";
        var result = await _examService.EditQuestionAsync(phong, input);
        if (result.NotFound)
            return NotFound();
        if (!result.Succeeded || result.Data == null)
            return ReturnError(result.ErrorMessage ?? "Không thể cập nhật câu hỏi.", manageUrl);

        if (IsAjaxRequest())
            return Json(new { success = true, stt = result.Data.Stt, dapAn = result.Data.DapAn, message = $"Đã cập nhật câu hỏi số {result.Data.Stt}!" });

        TempData["ExamSuccess"] = $"Đã cập nhật câu hỏi số {result.Data.Stt}!";
        return Redirect(manageUrl);
    }

    [HttpPost("/courses/exam/getQuestEdit")]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> GetQuestEdit([FromForm] string maPhong, [FromForm] int stt)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: true);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được truy xuất dữ liệu đáp án câu hỏi để sửa (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var question = phong.CauHoiThis.FirstOrDefault(q => q.Stt == stt);
        if (question == null)
            return NotFound();

        var (stem, options) = ExamQuestionParser.Parse(question.CauHoi);
        string Opt(string k) => options.FirstOrDefault(o => o.Key.Equals(k, StringComparison.OrdinalIgnoreCase))?.Text ?? string.Empty;

        return Json(new
        {
            success = true,
            maPhong = question.MaPhong,
            stt = question.Stt,
            cauHoi = question.CauHoi,
            stem,
            optionA = Opt("A"),
            optionB = Opt("B"),
            optionC = Opt("C"),
            optionD = Opt("D"),
            dapAn = CauHoiThi.ChuanHoaDapAn(question.DapAn),
            loiGiai = question.LoiGiai ?? string.Empty
        });
    }

    [HttpPost("/courses/exam/deleteQuest")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> DeleteQuest([FromForm] string maPhong, [FromForm] int stt)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var result = await _examService.DeleteQuestionAsync(phong, stt);
        if (result.NotFound)
            return NotFound();

        if (IsAjaxRequest())
            return Json(new { success = true, message = $"Đã xóa câu hỏi số {stt}." });

        TempData["ExamSuccess"] = $"Đã xóa câu hỏi số {stt} khỏi đề thi.";
        return Redirect($"/courses/exam/Manage/{maPhong}");
    }

    // ==================== 4. HỌC VIÊN VÀO PHÒNG THI & LÀM BÀI (CHỈ HỌC VIÊN ĐÃ THAM GIA LỚP — RBAC exams.take) ====================

    [HttpGet("/courses/exam/preExam/{id}")]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> PreExam(string id)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(id, asNoTracking: true);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được truy cập trang làm bài (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var now = _clock.Now;
        var myAnswers = await _examService.GetUserAnswersForExamAsync(maNd, phong.MaPhong);

        var myAttempts = phong.ThoiGianLamBais
            .Where(t => string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.LanThu)
            .ToList();

        var openAttempt = myAttempts.FirstOrDefault(t =>
            !t.KetThuc.HasValue && now < _examService.CalculateAttemptDeadline(phong, t));

        var history = myAttempts.Select(t =>
        {
            var deadline = _examService.CalculateAttemptDeadline(phong, t);
            var isDone = t.KetThuc.HasValue || now >= deadline;
            var answersForAttempt = myAnswers.Where(a => a.LanThu == t.LanThu).ToList();
            int correctCount = phong.CauHoiThis.Count(q =>
                answersForAttempt.Any(a => a.Stt == q.Stt && q.KiemTraDapAnDung(a.DapAn)));

            return new StudentAttemptSummaryVM
            {
                LanThu = t.LanThu,
                BatDau = t.BatDau,
                KetThuc = t.KetThuc ?? (isDone ? deadline : null),
                DiemSo = isDone ? phong.TinhDiemLanThi(maNd, t.LanThu, answersForAttempt) : 0.0,
                SoCauDung = correctCount,
                TongSoCau = phong.CauHoiThis.Count
            };
        }).ToList();

        var submittedHistory = history.Where(h => h.DaNopBai).ToList();
        var banRecord = phong.BiCamThis.FirstOrDefault(b => string.Equals(b.MaNd, maNd, StringComparison.OrdinalIgnoreCase));

        var vm = new PreExamVM
        {
            LopHoc = phong.MaLopNavigation,
            PhongThi = phong,
            SoCauHoi = phong.CauHoiThis.Count,
            DangMo = phong.DangTrongThoiGianMo(now),
            ChuaMo = now < phong.NgayMo,
            DaDong = now > phong.NgayDong,
            BiCamThi = banRecord != null,
            LyDoCamThi = banRecord?.LyDo,
            SoLuotDaLam = myAttempts.Count,
            SoLuotConLai = phong.SoLuotConLai(maNd),
            LanDangLam = openAttempt?.LanThu,
            DiemCaoNhat = submittedHistory.Count > 0 ? submittedHistory.Max(h => h.DiemSo) : null,
            LichSuLamBai = history,
            Sidebar = await _courseService.BuildSidebarAsync(phong.MaLopNavigation, maNd, User.IsInRole(RoleCodes.RoleNameAdmin))
        };

        return View("PreExam", vm);
    }

    [HttpPost("/courses/exam/ktMatKhau")]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> KtMatKhau([FromForm] string maPhong, [FromForm] string? matKhau = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: true);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được kiểm tra mật khẩu phòng thi (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        if (!phong.CoMatKhau)
            return Json(new { success = true, requiresPassword = false, valid = true });

        if (matKhau == null)
            return Json(new { success = true, requiresPassword = true, valid = false });

        var matched = string.Equals(phong.MatKhau!.Trim(), matKhau.Trim(), StringComparison.Ordinal);
        return Json(new
        {
            success = true,
            requiresPassword = true,
            valid = matched,
            message = matched ? "Mật khẩu chính xác." : "Mật khẩu phòng thi không chính xác."
        });
    }

    [HttpPost("/courses/exam/setWorkExam")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> SetWorkExam([FromForm] StartExamInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được khởi tạo lượt làm bài (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var preExamUrl = $"/courses/exam/preExam/{phong.MaPhong}";
        var startResult = await _examService.StartOrResumeAttemptAsync(phong, maNd, input.MatKhau);
        if (!startResult.Succeeded)
            return ReturnError(startResult.ErrorMessage ?? "Không thể bắt đầu làm bài.", preExamUrl);

        var workUrl = $"/courses/exam/workExam?maPhong={Uri.EscapeDataString(phong.MaPhong)}&lanThu={startResult.LanThu}";
        if (IsAjaxRequest())
            return Json(new { success = true, lanThu = startResult.LanThu, resumed = startResult.Resumed, redirectUrl = workUrl });

        return Redirect(workUrl);
    }

    [HttpGet("/courses/exam/workExam")]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> WorkExam(string maPhong, int? lanThu = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được vào trang làm bài (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        if (phong.BiCamThiBoiGiaoVien(maNd))
        {
            TempData["ExamError"] = "Bạn đang nằm trong danh sách cấm thi của phòng này.";
            return Redirect($"/courses/exam/preExam/{phong.MaPhong}");
        }

        var attemptQuery = phong.ThoiGianLamBais
            .Where(t => string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase));

        var attempt = lanThu.HasValue
            ? attemptQuery.FirstOrDefault(t => t.LanThu == lanThu.Value)
            : attemptQuery.OrderByDescending(t => t.LanThu).FirstOrDefault(t => !t.KetThuc.HasValue);

        if (attempt == null)
            return Redirect($"/courses/exam/preExam/{phong.MaPhong}");

        if (attempt.KetThuc.HasValue)
            return Redirect($"/courses/exam/viewExam?maPhong={Uri.EscapeDataString(phong.MaPhong)}&lanThu={attempt.LanThu}");

        var now = _clock.Now;
        var deadline = _examService.CalculateAttemptDeadline(phong, attempt);
        var remainingSeconds = (int)Math.Floor((deadline - now).TotalSeconds);

        if (remainingSeconds <= 0)
        {
            await _examService.FinalizeExpiredAttemptAsync(attempt, deadline);
            return Redirect($"/courses/exam/viewExam?maPhong={Uri.EscapeDataString(phong.MaPhong)}&lanThu={attempt.LanThu}");
        }

        var savedAnswerRows = await _examService.GetUserAnswersForExamAsync(maNd, phong.MaPhong, attempt.LanThu);
        var savedAnswers = savedAnswerRows.ToDictionary(a => a.Stt, a => a.DapAn);

        var questions = phong.CauHoiThis
            .OrderBy(q => q.Stt)
            .Select(q =>
            {
                var (stem, options) = ExamQuestionParser.Parse(q.CauHoi);
                var normalizedKey = CauHoiThi.ChuanHoaDapAn(q.DapAn);
                return new WorkExamQuestionVM
                {
                    Stt = q.Stt,
                    Stem = stem,
                    Options = options,
                    LaChonNhieu = normalizedKey.Contains(','),
                    DapAnDaChon = savedAnswers.GetValueOrDefault(q.Stt)
                };
            })
            .ToList();

        var vm = new WorkExamVM
        {
            LopHoc = phong.MaLopNavigation,
            PhongThi = phong,
            LanThu = attempt.LanThu,
            BatDau = attempt.BatDau,
            HanNopBai = deadline,
            SoGiayConLai = remainingSeconds,
            DanhSachCauHoi = questions
        };

        return View("WorkExam", vm);
    }

    [HttpPost("/courses/exam/setDapAnThi")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> SetDapAnThi([FromForm] SaveAnswerInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được lưu đáp án (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var saveResult = await _examService.SaveAnswerAsync(phong, maNd, input);
        if (saveResult.NotFound)
            return NotFound(new { success = false, message = saveResult.ErrorMessage });

        if (!saveResult.Succeeded)
            return BadRequest(new { success = false, expired = saveResult.Expired, message = saveResult.ErrorMessage });

        return Json(new
        {
            success = true,
            stt = input.Stt,
            dapAn = saveResult.NormalizedAnswer,
            answeredCount = saveResult.AnsweredCount,
            totalQuestions = saveResult.TotalQuestions
        });
    }

    [HttpPost("/courses/exam/setEndExam")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsTake)]
    public async Task<IActionResult> SetEndExam([FromForm] string maPhong, [FromForm] int lanThu)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ học viên đã tham gia lớp mới được nộp bài (người khác trả 403)
        if (!_courseService.CanTakeExamInCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var submitResult = await _examService.SubmitAttemptAsync(phong, maNd, lanThu);
        if (submitResult.NotFound || !submitResult.Succeeded)
            return NotFound();

        var viewUrl = $"/courses/exam/viewExam?maPhong={Uri.EscapeDataString(phong.MaPhong)}&lanThu={submitResult.LanThu}";
        var summaryMsg = $"Nộp bài thành công! Bạn đạt {submitResult.Score:0.##}/10 điểm ({submitResult.CorrectCount}/{submitResult.TotalQuestions} câu đúng).";

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                score = submitResult.Score,
                correctCount = submitResult.CorrectCount,
                totalQuestions = submitResult.TotalQuestions,
                canReview = submitResult.CanReview,
                redirectUrl = viewUrl,
                message = summaryMsg
            });
        }

        TempData["ExamSuccess"] = summaryMsg;
        return Redirect(viewUrl);
    }

    // ==================== 5. XEM ĐIỂM & XEM LẠI BÀI THI (RBAC grades.view + ROW-LEVEL SECURITY) ====================

    [HttpGet("/courses/exam/viewExam")]
    [Authorize(Policy = PermissionCodes.GradesView)]
    public async Task<IActionResult> ViewExam(string maPhong, int? lanThu = null, string? studentId = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(maPhong, asNoTracking: true);
        if (phong == null)
            return NotFound();

        var laChuLop = _courseService.CanManageCourse(phong.MaLopNavigation, maNd);
        var laHocVien = _courseService.IsEnrolledStudent(phong.MaLopNavigation, maNd);
        var targetMaNd = string.IsNullOrWhiteSpace(studentId) ? maNd : studentId.Trim();

        // Row-Level Security (khớp Phần 5.3 tài liệu RBAC):
        // - Giáo viên chủ lớp được xem bài thi của học viên trong lớp mình.
        // - Học viên đã tham gia lớp CHỈ được xem điểm & bài làm CỦA CHÍNH MÌNH.
        // - Người ngoài lớp hoặc học viên xem điểm người khác -> 403 Forbidden!
        if (!laChuLop)
        {
            if (!laHocVien || !string.Equals(targetMaNd, maNd, StringComparison.OrdinalIgnoreCase))
                return Forbid();
        }

        var targetUser = await _courseService.FindUserByIdAsync(targetMaNd, asNoTracking: true);
        if (targetUser == null)
            return NotFound();

        var now = _clock.Now;
        var studentAttempts = phong.ThoiGianLamBais
            .Where(t => string.Equals(t.MaNd, targetMaNd, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.LanThu)
            .ToList();

        var completedAttempts = studentAttempts
            .Where(t => t.KetThuc.HasValue || now >= _examService.CalculateAttemptDeadline(phong, t))
            .ToList();

        var selectedAttempt = lanThu.HasValue
            ? completedAttempts.FirstOrDefault(t => t.LanThu == lanThu.Value)
            : completedAttempts.FirstOrDefault();

        if (selectedAttempt == null)
            return Redirect(laChuLop ? $"/courses/exam/getPointExam?id={phong.MaPhong}" : $"/courses/exam/preExam/{phong.MaPhong}");

        var allStudentAnswers = await _examService.GetUserAnswersForExamAsync(targetMaNd, phong.MaPhong);

        var attemptAnswers = allStudentAnswers
            .Where(a => a.LanThu == selectedAttempt.LanThu)
            .ToDictionary(a => a.Stt, a => a.DapAn);

        var score = phong.TinhDiemLanThi(targetMaNd, selectedAttempt.LanThu, allStudentAnswers);

        int correctCount = 0;
        int wrongCount = 0;
        int blankCount = 0;
        var reviewItems = new List<ReviewQuestionItemVM>();

        foreach (var q in phong.CauHoiThis.OrderBy(x => x.Stt))
        {
            var studentAns = attemptAnswers.GetValueOrDefault(q.Stt);
            var isBlank = string.IsNullOrWhiteSpace(studentAns);
            var isCorrect = !isBlank && q.KiemTraDapAnDung(studentAns);

            if (isBlank) blankCount++;
            else if (isCorrect) correctCount++;
            else wrongCount++;

            if (phong.XemLai || laChuLop)
            {
                var (stem, options) = ExamQuestionParser.Parse(q.CauHoi);
                reviewItems.Add(new ReviewQuestionItemVM
                {
                    Stt = q.Stt,
                    Stem = stem,
                    Options = options,
                    DapAnHocSinh = CauHoiThi.ChuanHoaDapAn(studentAns),
                    DapAnDung = CauHoiThi.ChuanHoaDapAn(q.DapAn),
                    LoiGiai = q.LoiGiai,
                    TraLoiDung = isCorrect
                });
            }
        }

        var attemptSummaries = completedAttempts.Select(t =>
        {
            var ansList = allStudentAnswers.Where(a => a.LanThu == t.LanThu).ToList();
            return new StudentAttemptSummaryVM
            {
                LanThu = t.LanThu,
                BatDau = t.BatDau,
                KetThuc = t.KetThuc ?? _examService.CalculateAttemptDeadline(phong, t),
                DiemSo = phong.TinhDiemLanThi(targetMaNd, t.LanThu, ansList),
                SoCauDung = phong.CauHoiThis.Count(q => ansList.Any(a => a.Stt == q.Stt && q.KiemTraDapAnDung(a.DapAn))),
                TongSoCau = phong.CauHoiThis.Count
            };
        }).ToList();

        var vm = new ViewExamResultVM
        {
            LopHoc = phong.MaLopNavigation,
            PhongThi = phong,
            HocSinh = targetUser,
            LaChuLopXem = laChuLop,
            LanThu = selectedAttempt.LanThu,
            BatDau = selectedAttempt.BatDau,
            KetThuc = selectedAttempt.KetThuc ?? _examService.CalculateAttemptDeadline(phong, selectedAttempt),
            DiemSo = score,
            SoCauDung = correctCount,
            SoCauSai = wrongCount,
            SoCauBoTrong = blankCount,
            TongSoCau = phong.CauHoiThis.Count,
            ChoPhepXemChiTiet = phong.XemLai || laChuLop,
            TatCaLanThi = attemptSummaries,
            ChiTietCauHoi = reviewItems
        };

        return View("ViewExam", vm);
    }

    // ==================== 6. BẢNG ĐIỂM PHÒNG THI & CẤM THI (CHỈ CHỦ LỚP — RBAC grades.edit / exams.manage) ====================

    [HttpGet("/courses/exam/getPointExam")]
    [HttpGet("/courses/exam/getPointExam/{id}")]
    [Authorize(Policy = PermissionCodes.GradesEdit)]
    public async Task<IActionResult> GetPointExam(string id, string? format = null)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(id, asNoTracking: true);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được xem bảng tổng hợp điểm của phòng thi (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var allAnswers = await _examService.GetAllAnswersForExamAsync(phong.MaPhong);

        var now = _clock.Now;
        var rows = phong.MaLopNavigation.HocSinhThuocLops
            .Where(h => h.MaNdNavigation != null && !string.Equals(h.MaNd, phong.MaLopNavigation.MaNd, StringComparison.OrdinalIgnoreCase))
            .Select(h =>
            {
                var student = h.MaNdNavigation;
                var attempts = phong.ThoiGianLamBais
                    .Where(t => string.Equals(t.MaNd, student.MaNd, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(t => t.LanThu)
                    .ToList();

                var completed = attempts
                    .Where(t => t.KetThuc.HasValue || now >= _examService.CalculateAttemptDeadline(phong, t))
                    .ToList();

                var studentAns = allAnswers.Where(a => string.Equals(a.MaNd, student.MaNd, StringComparison.OrdinalIgnoreCase)).ToList();

                double? bestScore = null;
                int? bestAttempt = null;
                double? latestScore = null;
                DateTime? latestEnd = null;

                if (completed.Count > 0)
                {
                    var scored = completed
                        .Select(t => new
                        {
                            Attempt = t,
                            Score = phong.TinhDiemLanThi(student.MaNd, t.LanThu, studentAns)
                        })
                        .ToList();

                    var best = scored.OrderByDescending(x => x.Score).ThenByDescending(x => x.Attempt.LanThu).First();
                    bestScore = best.Score;
                    bestAttempt = best.Attempt.LanThu;

                    var latest = scored.First();
                    latestScore = latest.Score;
                    latestEnd = latest.Attempt.KetThuc ?? _examService.CalculateAttemptDeadline(phong, latest.Attempt);
                }

                var ban = phong.BiCamThis.FirstOrDefault(b => string.Equals(b.MaNd, student.MaNd, StringComparison.OrdinalIgnoreCase));

                return new StudentPointRowVM
                {
                    MaNd = student.MaNd,
                    HoTen = student.HoTen,
                    Email = student.Email,
                    AvatarUrl = student.LayUrlAvatar(),
                    SoLuotDaThi = attempts.Count,
                    DiemCaoNhat = bestScore,
                    DiemGanNhat = latestScore,
                    LanThiCaoNhat = bestAttempt,
                    LanNopGanNhat = latestEnd,
                    BiCamThi = ban != null,
                    LyDoCamThi = ban?.LyDo
                };
            })
            .OrderByDescending(r => r.DiemCaoNhat ?? -1)
            .ThenBy(r => r.HoTen)
            .ToList();

        var scoredRows = rows.Where(r => r.DiemCaoNhat.HasValue).ToList();
        var avgScore = scoredRows.Count == 0 ? 0.0 : Math.Round(scoredRows.Average(r => r.DiemCaoNhat!.Value), 2);
        var maxScore = scoredRows.Count == 0 ? 0.0 : scoredRows.Max(r => r.DiemCaoNhat!.Value);

        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase) || IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maPhong = phong.MaPhong,
                tenPhong = phong.TenPhong,
                totalStudents = rows.Count,
                testedStudents = scoredRows.Count,
                averageScore = avgScore,
                highestScore = maxScore,
                bannedStudents = rows.Count(r => r.BiCamThi),
                rows
            });
        }

        var vm = new ExamPointBoardVM
        {
            LopHoc = phong.MaLopNavigation,
            PhongThi = phong,
            TongHocVienLop = rows.Count,
            SoHocVienDaThi = scoredRows.Count,
            DiemTrungBinhLop = avgScore,
            DiemCaoNhatLop = maxScore,
            SoHocVienBiCam = rows.Count(r => r.BiCamThi),
            BangDiem = rows,
            Sidebar = await _courseService.BuildSidebarAsync(phong.MaLopNavigation, maNd, User.IsInRole(RoleCodes.RoleNameAdmin))
        };

        return View("PointBoard", vm);
    }

    [HttpPost("/courses/exam/setBanned")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ExamsManage)]
    public async Task<IActionResult> SetBanned([FromForm] ToggleBanInputVM input)
    {
        var maNd = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        var phong = await _examService.FindExamWithDetailsAsync(input.MaPhong, asNoTracking: false);
        if (phong == null)
            return NotFound();

        // Row-Level Security: Chỉ giáo viên chủ lớp mới được cấm thi hoặc gỡ cấm thi học viên (sai chủ lớp trả 403)
        if (!_courseService.CanManageCourse(phong.MaLopNavigation, maNd))
            return Forbid();

        var banResult = await _examService.ToggleStudentBanAsync(phong, input);
        if (!banResult.Succeeded)
            return BadRequest(new { success = false, message = banResult.Message });

        if (IsAjaxRequest())
            return Json(new { success = true, banned = banResult.Banned, message = banResult.Message });

        TempData["ExamSuccess"] = banResult.Message;
        return Redirect($"/courses/exam/getPointExam?id={phong.MaPhong}");
    }

    private IActionResult ReturnError(string message, string fallbackUrl)
    {
        if (IsAjaxRequest())
            return BadRequest(new { success = false, message });

        TempData["ExamError"] = message;
        return Redirect(fallbackUrl);
    }
}
