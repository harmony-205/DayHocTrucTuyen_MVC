using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Services;

public sealed class ExamService : IExamService
{
    private readonly DayHocTrucTuyenContext _context;
    private readonly ICourseService _courseService;
    private readonly IDateTimeProvider _clock;

    public ExamService(
        DayHocTrucTuyenContext context,
        ICourseService courseService,
        IDateTimeProvider clock)
    {
        _context = context;
        _courseService = courseService;
        _clock = clock;
    }

    public async Task<PhongThi?> FindExamWithDetailsAsync(
        string maPhong,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(maPhong))
            return null;

        var key = maPhong.Trim();
        var query = _context.PhongThis
            .Include(p => p.MaLopNavigation)
                .ThenInclude(l => l.MaNdNavigation)
            .Include(p => p.MaLopNavigation)
                .ThenInclude(l => l.LopThuocTags)
                    .ThenInclude(lt => lt.MaTagNavigation)
            .Include(p => p.MaLopNavigation)
                .ThenInclude(l => l.HocSinhThuocLops)
                    .ThenInclude(h => h.MaNdNavigation)
            .Include(p => p.CauHoiThis)
            .Include(p => p.ThoiGianLamBais)
            .Include(p => p.BiCamThis)
            .AsQueryable();

        if (asNoTracking)
            query = query.AsNoTrackingWithIdentityResolution();

        return await query.FirstOrDefaultAsync(p => p.MaPhong == key, cancellationToken);
    }

    public async Task<List<PhongThi>> GetExamsByCourseAsync(string maLop, CancellationToken cancellationToken = default)
    {
        return await _context.PhongThis
            .AsNoTrackingWithIdentityResolution()
            .Where(p => p.MaLop == maLop)
            .Include(p => p.CauHoiThis)
            .Include(p => p.ThoiGianLamBais)
            .Include(p => p.BiCamThis)
            .OrderByDescending(p => p.NgayTao)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CauTraLoi>> GetUserAnswersForExamsAsync(
        string maNd,
        IReadOnlyCollection<string> maPhongs,
        CancellationToken cancellationToken = default)
    {
        if (maPhongs.Count == 0)
            return new List<CauTraLoi>();

        return await _context.CauTraLois
            .AsNoTracking()
            .Where(a => a.MaNd == maNd && maPhongs.Contains(a.MaPhong))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CauTraLoi>> GetUserAnswersForExamAsync(
        string maNd,
        string maPhong,
        int? lanThu = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CauTraLois
            .AsNoTracking()
            .Where(a => a.MaPhong == maPhong && a.MaNd == maNd);

        if (lanThu.HasValue)
            query = query.Where(a => a.LanThu == lanThu.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<List<CauTraLoi>> GetAllAnswersForExamAsync(string maPhong, CancellationToken cancellationToken = default)
    {
        return await _context.CauTraLois
            .AsNoTracking()
            .Where(a => a.MaPhong == maPhong)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamCommandResult<PhongThi>> CreateExamAsync(
        LopHoc lop,
        string actorMaNd,
        CreateExamInputVM input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input.TenPhong))
            return ExamCommandResult<PhongThi>.Fail("Vui lòng nhập tên phòng thi.");

        if (input.NgayDong <= input.NgayMo)
            return ExamCommandResult<PhongThi>.Fail("Thời điểm đóng phòng thi phải sau thời điểm mở phòng thi.");

        if (input.ThoiLuong < 1 || input.ThoiLuong > 360)
            return ExamCommandResult<PhongThi>.Fail("Thời lượng làm bài phải từ 1 đến 360 phút.");

        if (input.LuotThi < 1 || input.LuotThi > 100)
            return ExamCommandResult<PhongThi>.Fail("Số lượt thi cho phép phải từ 1 đến 100.");

        var maPhong = await _context.SinhMaPhongThiMoiAsync();
        var phong = new PhongThi
        {
            MaPhong = maPhong,
            MaLop = lop.MaLop,
            TenPhong = input.TenPhong.Trim(),
            NgayTao = _clock.Now,
            MatKhau = string.IsNullOrWhiteSpace(input.MatKhau) ? null : input.MatKhau.Trim(),
            NgayMo = input.NgayMo,
            NgayDong = input.NgayDong,
            ThoiLuong = input.ThoiLuong,
            LuotThi = input.LuotThi,
            XemLai = input.XemLai
        };

        _context.PhongThis.Add(phong);

        // Phát thông báo bài thi mới cho toàn bộ học viên đã tham gia lớp
        var studentIds = lop.HocSinhThuocLops
            .Select(h => h.MaNd)
            .Where(uid => !string.Equals(uid, actorMaNd, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (studentIds.Count > 0)
        {
            var currentTbCode = await _context.SinhMaThongBaoMoiAsync();
            var baseUtc = _clock.UtcNow;
            for (int i = 0; i < studentIds.Count; i++)
            {
                var tbCode = i == 0
                    ? currentTbCode
                    : DayHocTrucTuyenContext.TangMaDinhDang(currentTbCode, "TB", 5);
                currentTbCode = tbCode;

                _context.ThongBaos.Add(new ThongBao
                {
                    MaTb = tbCode,
                    MaNd = studentIds[i],
                    ThoiGian = baseUtc.AddTicks(i),
                    LoaiTb = "EXAM",
                    TieuDe = "Bài thi mới",
                    NoiDung = $"Từ lớp: {lop.TenLop} — {phong.TenPhong}",
                    TrangThai = false,
                    LienKet = $"/courses/exam/preExam/{maPhong}"
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return ExamCommandResult<PhongThi>.Ok(phong);
    }

    public async Task<ExamCommandResult<PhongThi>> EditExamAsync(
        PhongThi phong,
        EditExamInputVM input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input.TenPhong))
            return ExamCommandResult<PhongThi>.Fail("Vui lòng nhập tên phòng thi.");

        if (input.NgayDong <= input.NgayMo)
            return ExamCommandResult<PhongThi>.Fail("Thời điểm đóng phải sau thời điểm mở phòng thi.");

        if (input.ThoiLuong < 1 || input.ThoiLuong > 360)
            return ExamCommandResult<PhongThi>.Fail("Thời lượng làm bài phải từ 1 đến 360 phút.");

        if (input.LuotThi < 1 || input.LuotThi > 100)
            return ExamCommandResult<PhongThi>.Fail("Số lượt thi cho phép phải từ 1 đến 100.");

        phong.TenPhong = input.TenPhong.Trim();
        phong.MatKhau = string.IsNullOrWhiteSpace(input.MatKhau) ? null : input.MatKhau.Trim();
        phong.NgayMo = input.NgayMo;
        phong.NgayDong = input.NgayDong;
        phong.ThoiLuong = input.ThoiLuong;
        phong.LuotThi = input.LuotThi;
        phong.XemLai = input.XemLai;

        await _context.SaveChangesAsync(cancellationToken);
        return ExamCommandResult<PhongThi>.Ok(phong);
    }

    public async Task<ExamCommandResult<CauHoiThi>> CreateQuestionAsync(
        PhongThi phong,
        SaveQuestionInputVM input,
        CancellationToken cancellationToken = default)
    {
        var fullQuestion = ResolveQuestionText(input);
        var normalizedAnswer = CauHoiThi.ChuanHoaDapAn(input.DapAn);

        if (string.IsNullOrWhiteSpace(fullQuestion))
            return ExamCommandResult<CauHoiThi>.Fail("Vui lòng nhập nội dung câu hỏi.");

        if (string.IsNullOrWhiteSpace(normalizedAnswer))
            return ExamCommandResult<CauHoiThi>.Fail("Vui lòng chọn ít nhất một đáp án đúng (A, B, C hoặc D).");

        var nextStt = phong.CauHoiThis.Count == 0 ? 1 : phong.CauHoiThis.Max(q => q.Stt) + 1;
        var newQuestion = new CauHoiThi
        {
            Stt = nextStt,
            MaPhong = phong.MaPhong,
            CauHoi = fullQuestion,
            DapAn = normalizedAnswer,
            LoiGiai = string.IsNullOrWhiteSpace(input.LoiGiai) ? null : input.LoiGiai.Trim()
        };

        _context.CauHoiThis.Add(newQuestion);
        await _context.SaveChangesAsync(cancellationToken);
        return ExamCommandResult<CauHoiThi>.Ok(newQuestion);
    }

    public async Task<ExamCommandResult<CauHoiThi>> EditQuestionAsync(
        PhongThi phong,
        SaveQuestionInputVM input,
        CancellationToken cancellationToken = default)
    {
        var question = phong.CauHoiThis.FirstOrDefault(q => q.Stt == input.Stt);
        if (question == null)
            return ExamCommandResult<CauHoiThi>.Missing("Không tìm thấy câu hỏi cần sửa.");

        var fullQuestion = ResolveQuestionText(input);
        var normalizedAnswer = CauHoiThi.ChuanHoaDapAn(input.DapAn);

        if (string.IsNullOrWhiteSpace(fullQuestion))
            return ExamCommandResult<CauHoiThi>.Fail("Vui lòng nhập nội dung câu hỏi.");

        if (string.IsNullOrWhiteSpace(normalizedAnswer))
            return ExamCommandResult<CauHoiThi>.Fail("Đáp án đúng không được để trống.");

        question.CauHoi = fullQuestion;
        question.DapAn = normalizedAnswer;
        question.LoiGiai = string.IsNullOrWhiteSpace(input.LoiGiai) ? null : input.LoiGiai.Trim();

        await _context.SaveChangesAsync(cancellationToken);
        return ExamCommandResult<CauHoiThi>.Ok(question);
    }

    public async Task<ExamCommandResult<bool>> DeleteQuestionAsync(
        PhongThi phong,
        int stt,
        CancellationToken cancellationToken = default)
    {
        var question = phong.CauHoiThis.FirstOrDefault(q => q.Stt == stt);
        if (question == null)
            return ExamCommandResult<bool>.Missing("Không tìm thấy câu hỏi cần xóa.");

        var relatedAnswers = await _context.CauTraLois
            .Where(a => a.MaPhong == phong.MaPhong && a.Stt == stt)
            .ToListAsync(cancellationToken);

        if (relatedAnswers.Count > 0)
            _context.CauTraLois.RemoveRange(relatedAnswers);

        _context.CauHoiThis.Remove(question);
        await _context.SaveChangesAsync(cancellationToken);
        return ExamCommandResult<bool>.Ok(true);
    }

    public async Task<ExamStartResult> StartOrResumeAttemptAsync(
        PhongThi phong,
        string maNd,
        string? matKhau,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.Now;

        if (!phong.MaLopNavigation.TrangThai)
            return ExamStartResult.Fail("Lớp học đang ngừng hoạt động, không thể làm bài thi.");

        if (phong.CauHoiThis.Count == 0)
            return ExamStartResult.Fail("Phòng thi chưa có câu hỏi nào. Vui lòng chờ giáo viên cập nhật đề.");

        // Điều kiện 1: Kiểm tra trạng thái BiCamThi
        var banRecord = phong.BiCamThis.FirstOrDefault(b => string.Equals(b.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
        if (banRecord != null)
        {
            var reason = string.IsNullOrWhiteSpace(banRecord.LyDo) ? "Vi phạm quy chế phòng thi" : banRecord.LyDo;
            return ExamStartResult.Fail($"Bạn đã bị giáo viên cấm thi phòng này. Lý do: {reason}.");
        }

        // Điều kiện 2: Kiểm tra khung giờ mở/đóng [Ngay_Mo, Ngay_Dong]
        if (!phong.DangTrongThoiGianMo(now))
        {
            var timeMsg = now < phong.NgayMo
                ? $"Phòng thi chưa mở (mở lúc {phong.NgayMo:dd/MM/yyyy HH:mm})."
                : $"Phòng thi đã đóng từ {phong.NgayDong:dd/MM/yyyy HH:mm}.";
            return ExamStartResult.Fail(timeMsg);
        }

        // Kiểm tra lượt dang dở còn hạn
        var myAttempts = phong.ThoiGianLamBais
            .Where(t => string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.LanThu)
            .ToList();

        var openAttempt = myAttempts.FirstOrDefault(t => !t.KetThuc.HasValue);
        if (openAttempt != null)
        {
            var deadline = CalculateAttemptDeadline(phong, openAttempt);
            if (now < deadline)
                return ExamStartResult.Ok(openAttempt.LanThu, resumed: true);

            openAttempt.KetThuc = deadline;
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Điều kiện 3: Kiểm tra mật khẩu phòng thi (nếu có)
        if (phong.CoMatKhau && !string.Equals(phong.MatKhau!.Trim(), matKhau?.Trim(), StringComparison.Ordinal))
            return ExamStartResult.Fail("Mật khẩu phòng thi không chính xác.");

        // Điều kiện 4: Kiểm tra giới hạn số lượt thi (Luot_Thi)
        if (myAttempts.Count >= phong.LuotThi)
            return ExamStartResult.Fail($"Bạn đã sử dụng hết {phong.LuotThi} lượt làm bài cho phép.");

        var nextLanThu = myAttempts.Count == 0 ? 1 : myAttempts.Max(t => t.LanThu) + 1;
        var newAttempt = new ThoiGianLamBai
        {
            MaNd = maNd,
            MaPhong = phong.MaPhong,
            LanThu = nextLanThu,
            BatDau = now,
            KetThuc = null
        };

        _context.ThoiGianLamBais.Add(newAttempt);
        await _context.SaveChangesAsync(cancellationToken);
        return ExamStartResult.Ok(nextLanThu, resumed: false);
    }

    public async Task FinalizeExpiredAttemptAsync(
        ThoiGianLamBai attempt,
        DateTime deadline,
        CancellationToken cancellationToken = default)
    {
        attempt.KetThuc = deadline;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ExamSaveAnswerResult> SaveAnswerAsync(
        PhongThi phong,
        string maNd,
        SaveAnswerInputVM input,
        CancellationToken cancellationToken = default)
    {
        var attempt = phong.ThoiGianLamBais.FirstOrDefault(t =>
            string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase) && t.LanThu == input.LanThu);

        if (attempt == null)
            return new ExamSaveAnswerResult(false, ErrorMessage: "Không tìm thấy lượt làm bài hợp lệ.");

        if (attempt.KetThuc.HasValue)
            return new ExamSaveAnswerResult(false, Expired: true, ErrorMessage: "Lượt thi này đã kết thúc, không thể thay đổi đáp án.");

        var deadline = CalculateAttemptDeadline(phong, attempt);
        if (_clock.Now > deadline.AddSeconds(15))
        {
            attempt.KetThuc = deadline;
            await _context.SaveChangesAsync(cancellationToken);
            return new ExamSaveAnswerResult(false, Expired: true, ErrorMessage: "Đã hết thời gian làm bài!");
        }

        if (!phong.CauHoiThis.Any(q => q.Stt == input.Stt))
            return new ExamSaveAnswerResult(false, NotFound: true, ErrorMessage: "Câu hỏi không tồn tại trong đề thi.");

        var normalized = CauHoiThi.ChuanHoaDapAn(input.DapAn);
        var existingAnswer = await _context.CauTraLois.FirstOrDefaultAsync(
            a => a.MaPhong == phong.MaPhong && a.Stt == input.Stt && a.MaNd == maNd && a.LanThu == input.LanThu,
            cancellationToken);

        if (existingAnswer == null)
        {
            _context.CauTraLois.Add(new CauTraLoi
            {
                Stt = input.Stt,
                MaPhong = phong.MaPhong,
                MaNd = maNd,
                LanThu = input.LanThu,
                DapAn = string.IsNullOrEmpty(normalized) ? null : normalized
            });
        }
        else
        {
            existingAnswer.DapAn = string.IsNullOrEmpty(normalized) ? null : normalized;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var answeredCount = await _context.CauTraLois.CountAsync(
            a => a.MaPhong == phong.MaPhong && a.MaNd == maNd && a.LanThu == input.LanThu && !string.IsNullOrEmpty(a.DapAn),
            cancellationToken);

        return new ExamSaveAnswerResult(
            Succeeded: true,
            NormalizedAnswer: normalized,
            AnsweredCount: answeredCount,
            TotalQuestions: phong.CauHoiThis.Count);
    }

    public async Task<ExamSubmitResult> SubmitAttemptAsync(
        PhongThi phong,
        string maNd,
        int lanThu,
        CancellationToken cancellationToken = default)
    {
        var attempt = phong.ThoiGianLamBais.FirstOrDefault(t =>
            string.Equals(t.MaNd, maNd, StringComparison.OrdinalIgnoreCase) && t.LanThu == lanThu);

        if (attempt == null)
            return new ExamSubmitResult(false, NotFound: true);

        if (!attempt.KetThuc.HasValue)
        {
            var now = _clock.Now;
            var deadline = CalculateAttemptDeadline(phong, attempt);
            attempt.KetThuc = now < deadline ? now : deadline;
            await _context.SaveChangesAsync(cancellationToken);
        }

        var answers = await _context.CauTraLois
            .AsNoTracking()
            .Where(a => a.MaPhong == phong.MaPhong && a.MaNd == maNd && a.LanThu == attempt.LanThu)
            .ToListAsync(cancellationToken);

        var score = phong.TinhDiemLanThi(maNd, attempt.LanThu, answers);
        var correctCount = phong.CauHoiThis.Count(q =>
            answers.Any(a => a.Stt == q.Stt && q.KiemTraDapAnDung(a.DapAn)));

        return new ExamSubmitResult(
            Succeeded: true,
            NotFound: false,
            Score: score,
            CorrectCount: correctCount,
            TotalQuestions: phong.CauHoiThis.Count,
            CanReview: phong.XemLai,
            LanThu: attempt.LanThu);
    }

    public async Task<ExamBanResult> ToggleStudentBanAsync(
        PhongThi phong,
        ToggleBanInputVM input,
        CancellationToken cancellationToken = default)
    {
        if (!_courseService.IsEnrolledStudent(phong.MaLopNavigation, input.MaNd))
            return new ExamBanResult(false, false, "Người dùng này không phải là học viên của lớp học.");

        var existingBan = phong.BiCamThis.FirstOrDefault(b =>
            string.Equals(b.MaNd, input.MaNd, StringComparison.OrdinalIgnoreCase));

        bool banned;
        string notiTitle;
        string notiBody;

        if (existingBan != null)
        {
            _context.BiCamThis.Remove(existingBan);
            banned = false;
            notiTitle = "Đã gỡ lệnh cấm thi";
            notiBody = $"Giáo viên đã gỡ lệnh cấm thi phòng '{phong.TenPhong}' (Lớp {phong.MaLopNavigation.TenLop}).";
        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(input.LyDo) ? "Vi phạm quy chế phòng thi." : input.LyDo.Trim();
            _context.BiCamThis.Add(new BiCamThi
            {
                MaNd = input.MaNd,
                MaPhong = phong.MaPhong,
                LyDo = reason
            });
            banned = true;
            notiTitle = "Thông báo cấm thi";
            notiBody = $"Bạn bị cấm thi phòng '{phong.TenPhong}' — Lý do: {reason}";
        }

        var maTb = await _context.SinhMaThongBaoMoiAsync();
        _context.ThongBaos.Add(new ThongBao
        {
            MaTb = maTb,
            MaNd = input.MaNd,
            ThoiGian = _clock.UtcNow,
            LoaiTb = "EXAM",
            TieuDe = notiTitle,
            NoiDung = notiBody,
            TrangThai = false,
            LienKet = $"/courses/exam/preExam/{phong.MaPhong}"
        });

        await _context.SaveChangesAsync(cancellationToken);

        var msg = banned ? "Đã cấm thi học viên khỏi phòng thi này." : "Đã gỡ lệnh cấm thi cho học viên.";
        return new ExamBanResult(true, banned, msg);
    }

    public DateTime CalculateAttemptDeadline(PhongThi phong, ThoiGianLamBai attempt)
    {
        var personalDeadline = attempt.BatDau.AddMinutes(phong.ThoiLuong);
        return personalDeadline < phong.NgayDong ? personalDeadline : phong.NgayDong;
    }

    public string ResolveQuestionText(SaveQuestionInputVM input)
    {
        var stem = input.CauHoi?.Trim() ?? string.Empty;
        var hasSeparateOptions = !string.IsNullOrWhiteSpace(input.OptionA)
                                 || !string.IsNullOrWhiteSpace(input.OptionB)
                                 || !string.IsNullOrWhiteSpace(input.OptionC)
                                 || !string.IsNullOrWhiteSpace(input.OptionD);

        if (hasSeparateOptions && !string.IsNullOrWhiteSpace(stem))
            return ExamQuestionParser.Compose(stem, input.OptionA, input.OptionB, input.OptionC, input.OptionD);

        return stem;
    }

    public string XepLoaiDiem(double diem)
    {
        if (diem < 0 || diem > 10)
            throw new ArgumentOutOfRangeException(nameof(diem), "Điểm thi phải nằm trong khoảng từ 0 đến 10.");

        if (diem >= 8.5) return "Giỏi";
        if (diem >= 7.0) return "Khá";
        if (diem >= 5.5) return "Trung bình";
        return "Yếu";
    }
}
