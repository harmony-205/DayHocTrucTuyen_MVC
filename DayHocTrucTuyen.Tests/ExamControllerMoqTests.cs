using System.Security.Claims;
using DayHocTrucTuyen.Areas.Courses.Controllers;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Courses;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace DayHocTrucTuyen.Tests;

/// <summary>
/// Unit Test chuẩn AAA cô lập 100% ExamController bằng Moq (KHÔNG kết nối CSDL).
/// Mock toàn bộ phụ thuộc IExamService, ICourseService, IDateTimeProvider;
/// kiểm chứng ActionResult (View/Json/Redirect/403 Forbid/404 NotFound/Challenge)
/// kèm Mock.Verify với Times.Once và Times.Never.
/// </summary>
public class ExamControllerMoqTests
{
    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static ExamController CreateController(
        Mock<IExamService> mockExam,
        Mock<ICourseService> mockCourse,
        Mock<IDateTimeProvider> mockClock,
        string? maNd,
        string? roleClaim = RoleCodes.RoleNameTeacher,
        bool isAjax = false)
    {
        var controller = new ExamController(mockExam.Object, mockCourse.Object, mockClock.Object);
        var httpContext = new DefaultHttpContext();

        if (isAjax)
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            httpContext.Request.Headers["Accept"] = "application/json";
        }

        if (!string.IsNullOrWhiteSpace(maNd))
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, maNd) };
            if (!string.IsNullOrWhiteSpace(roleClaim))
                claims.Add(new Claim(ClaimTypes.Role, roleClaim));
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestCookie"));
        }

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new DummyTempDataProvider());
        return controller;
    }

    private static LopHoc BuildCourse(string maLop = "L000003", string ownerId = "U000006") => new()
    {
        MaLop = maLop,
        MaNd = ownerId,
        TenLop = "Lập Trình Web Nâng Cao",
        BiDanh = "web-nang-cao",
        TrangThai = true,
        MaNdNavigation = new NguoiDung { MaNd = ownerId, HoLot = "Hồ Ánh", Ten = "Nguyệt", Email = "owner@test.local" },
        HocSinhThuocLops = new List<HocSinhThuocLop>
        {
            new()
            {
                MaLop = maLop,
                MaNd = "U000003",
                MaNdNavigation = new NguoiDung { MaNd = "U000003", HoLot = "Ngô Minh", Ten = "Nguyệt", Email = "student@test.local" }
            }
        }
    };

    private static PhongThi BuildExam(LopHoc lop, string maPhong = "P000001", string? matKhau = null) => new()
    {
        MaPhong = maPhong,
        MaLop = lop.MaLop,
        MaLopNavigation = lop,
        TenPhong = "Kiểm tra chương 1",
        MatKhau = matKhau,
        NgayTao = new DateTime(2026, 6, 1, 8, 0, 0),
        NgayMo = new DateTime(2026, 6, 1, 8, 0, 0),
        NgayDong = new DateTime(2026, 6, 30, 23, 59, 0),
        ThoiLuong = 30,
        LuotThi = 2,
        XemLai = true,
        CauHoiThis = new List<CauHoiThi>
        {
            new() { Stt = 1, MaPhong = maPhong, CauHoi = "Câu 1?\nA. A1\nB. B1", DapAn = "A" }
        }
    };

    // ==================== 1. CHALLENGE & 404 NOT FOUND ====================

    [Fact]
    public async Task List_ChuaDangNhap_TraVeChallengeVaKhongGoiCourseService()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: null);

        // Act
        var result = await controller.List("L000003");

        // Assert
        Assert.IsType<ChallengeResult>(result);
        mockCourse.Verify(
            c => c.FindCourseAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Manage_PhongThiKhongTonTai_TraVe404NotFoundVaKhongKiemTraQuyenChuLop()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        mockExam.Setup(e => e.FindExamWithDetailsAsync("P999999", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PhongThi?)null);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000006");

        // Act
        var result = await controller.Manage("P999999");

        // Assert
        Assert.IsType<NotFoundResult>(result);
        mockExam.Verify(e => e.FindExamWithDetailsAsync("P999999", true, It.IsAny<CancellationToken>()), Times.Once);
        mockCourse.Verify(c => c.CanManageCourse(It.IsAny<LopHoc>(), It.IsAny<string?>()), Times.Never);
    }

    // ==================== 2. GIÁO VIÊN QUẢN LÝ ĐỀ (ROW-LEVEL SECURITY + VERIFY ONCE / NEVER) ====================

    [Fact]
    public async Task Manage_GiaoVienKhongPhaiChuLop_TraVe403ForbidVaKhongTaiSidebar()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000002")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000002");

        // Act
        var result = await controller.Manage("P000001");

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockCourse.Verify(c => c.CanManageCourse(lop, "U000002"), Times.Once);
        mockCourse.Verify(
            c => c.BuildSidebarAsync(It.IsAny<LopHoc>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Manage_DungGiaoVienChuLop_TraVeViewManageVaGoiBuildSidebarDungMotLan()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000006")).Returns(true);
        mockCourse.Setup(c => c.BuildSidebarAsync(lop, "U000006", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ClassroomSidebarVM { LopHoc = lop, LaChuLop = true });

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000006");

        // Act
        var result = await controller.Manage("P000001");

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("Manage", viewResult.ViewName);
        var model = Assert.IsType<ExamManageVM>(viewResult.Model);
        Assert.Single(model.DanhSachCauHoi);
        mockCourse.Verify(c => c.BuildSidebarAsync(lop, "U000006", false, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateExam_GiaoVienKhongPhaiChuLop_TraVe403ForbidVaKhongGoiCreateExamAsync()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var input = new CreateExamInputVM
        {
            MaLop = "L000003",
            TenPhong = "Đề thi giả mạo",
            NgayMo = new DateTime(2026, 6, 1),
            NgayDong = new DateTime(2026, 6, 2),
            ThoiLuong = 30,
            LuotThi = 1
        };

        mockCourse.Setup(c => c.FindCourseAsync("L000003", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lop);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000002")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000002", isAjax: true);

        // Act
        var result = await controller.CreateExam(input);

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockExam.Verify(
            e => e.CreateExamAsync(It.IsAny<LopHoc>(), It.IsAny<string>(), It.IsAny<CreateExamInputVM>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateExam_DungGiaoVienChuLop_GoiCreateExamAsyncDungMotLanVaTraVeJsonThanhCong()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var created = BuildExam(lop, maPhong: "P000099");
        var input = new CreateExamInputVM
        {
            MaLop = "L000003",
            TenPhong = "Đề thi cuối kỳ",
            NgayMo = new DateTime(2026, 6, 1),
            NgayDong = new DateTime(2026, 6, 20),
            ThoiLuong = 45,
            LuotThi = 2
        };

        mockCourse.Setup(c => c.FindCourseAsync("L000003", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lop);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000006")).Returns(true);
        mockExam.Setup(e => e.CreateExamAsync(lop, "U000006", input, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExamCommandResult<PhongThi>.Ok(created));

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000006", isAjax: true);

        // Act
        var result = await controller.CreateExam(input);

        // Assert
        Assert.IsType<JsonResult>(result);
        mockExam.Verify(
            e => e.CreateExamAsync(lop, "U000006", input, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteQuest_GiaoVienKhacKhongPhaiChuLop_TraVe403ForbidVaKhongGoiDeleteQuestionAsync()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000002")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000002", isAjax: true);

        // Act
        var result = await controller.DeleteQuest("P000001", 1);

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockExam.Verify(
            e => e.DeleteQuestionAsync(It.IsAny<PhongThi>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SetBanned_DungChuLop_GoiToggleStudentBanDungMotLanVaTraVeRedirect()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);
        var input = new ToggleBanInputVM { MaPhong = "P000001", MaNd = "U000003", LyDo = "Trao đổi tài liệu" };

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000006")).Returns(true);
        mockExam.Setup(e => e.ToggleStudentBanAsync(phong, input, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExamBanResult(true, true, "Đã cấm thi học viên."));

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000006", isAjax: false);

        // Act
        var result = await controller.SetBanned(input);

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/courses/exam/getPointExam?id=P000001", redirect.Url);
        mockExam.Verify(e => e.ToggleStudentBanAsync(phong, input, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetPointExam_GiaoVienKhacKhongPhaiChuLop_TraVe403ForbidVaKhongTaiCauTraLoi()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000002")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000002");

        // Act
        var result = await controller.GetPointExam("P000001");

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockExam.Verify(
            e => e.GetAllAnswersForExamAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ==================== 3. HỌC VIÊN LÀM BÀI & XEM ĐIỂM (THEORY + VERIFY ONCE / NEVER) ====================

    [Fact]
    public async Task SetWorkExam_HocVienChuaThamGiaLop_TraVe403ForbidVaKhongKhoiTaoLuotThi()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000099")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000099", roleClaim: RoleCodes.RoleNameStudent);

        // Act
        var result = await controller.SetWorkExam(new StartExamInputVM { MaPhong = "P000001" });

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockExam.Verify(
            e => e.StartOrResumeAttemptAsync(It.IsAny<PhongThi>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SetWorkExam_HocVienDaThamGiaLop_GoiStartOrResumeAttemptDungMotLanVaRedirectSangWorkExam()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop, matKhau: "ABC123");

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000003")).Returns(true);
        mockExam.Setup(e => e.StartOrResumeAttemptAsync(phong, "U000003", "ABC123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExamStartResult.Ok(lanThu: 1, resumed: false));

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000003", roleClaim: RoleCodes.RoleNameStudent);

        // Act
        var result = await controller.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "ABC123" });

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/courses/exam/workExam?maPhong=P000001&lanThu=1", redirect.Url);
        mockExam.Verify(
            e => e.StartOrResumeAttemptAsync(phong, "U000003", "ABC123", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("SECRET99", "SECRET99", true)]
    [InlineData("SECRET99", "wrong-pass", false)]
    [InlineData("SECRET99", null, false)]
    public async Task KtMatKhau_HocVienDaThamGia_KiemTraDungSaiMatKhauPhongThi(
        string examPassword,
        string? submittedPassword,
        bool expectedValid)
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop, matKhau: examPassword);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000003")).Returns(true);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000003", roleClaim: RoleCodes.RoleNameStudent);

        // Act
        var result = await controller.KtMatKhau("P000001", submittedPassword);

        // Assert
        var json = Assert.IsType<JsonResult>(result);
        Assert.NotNull(json.Value);
        var validProp = json.Value!.GetType().GetProperty("valid");
        Assert.NotNull(validProp);
        Assert.Equal(expectedValid, (bool)validProp!.GetValue(json.Value)!);
        mockCourse.Verify(c => c.CanTakeExamInCourse(lop, "U000003"), Times.Once);
    }

    [Fact]
    public async Task WorkExam_LuotThiDaHetGioTheoClockGiaLap_ChotLuotThiDungMotLanVaRedirectSangViewExam()
    {
        // Arrange: dùng Mock IDateTimeProvider cố định thời gian sau hạn nộp bài 1 phút
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);
        var attempt = new ThoiGianLamBai
        {
            MaNd = "U000003",
            MaPhong = "P000001",
            LanThu = 1,
            BatDau = new DateTime(2026, 6, 10, 9, 0, 0),
            KetThuc = null
        };
        var deadline = new DateTime(2026, 6, 10, 9, 30, 0);
        phong.ThoiGianLamBais.Add(attempt);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000003")).Returns(true);
        mockClock.Setup(c => c.Now).Returns(new DateTime(2026, 6, 10, 9, 31, 0));
        mockExam.Setup(e => e.CalculateAttemptDeadline(phong, attempt)).Returns(deadline);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000003", roleClaim: RoleCodes.RoleNameStudent);

        // Act
        var result = await controller.WorkExam("P000001", lanThu: 1);

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/courses/exam/viewExam?maPhong=P000001&lanThu=1", redirect.Url);
        mockExam.Verify(e => e.FinalizeExpiredAttemptAsync(attempt, deadline, It.IsAny<CancellationToken>()), Times.Once);
        mockExam.Verify(
            e => e.GetUserAnswersForExamAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SetDapAnThi_HocVienHopLe_GoiSaveAnswerAsyncDungMotLanVaTraVeJson()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);
        var input = new SaveAnswerInputVM { MaPhong = "P000001", LanThu = 1, Stt = 1, DapAn = "A" };

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000003")).Returns(true);
        mockExam.Setup(e => e.SaveAnswerAsync(phong, "U000003", input, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExamSaveAnswerResult(true, "A", AnsweredCount: 1, TotalQuestions: 1));

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000003", roleClaim: RoleCodes.RoleNameStudent, isAjax: true);

        // Act
        var result = await controller.SetDapAnThi(input);

        // Assert
        Assert.IsType<JsonResult>(result);
        mockExam.Verify(e => e.SaveAnswerAsync(phong, "U000003", input, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetEndExam_HocVienNgoaiLop_TraVe403ForbidVaKhongGoiSubmitAttemptAsync()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanTakeExamInCourse(lop, "U000099")).Returns(false);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000099", roleClaim: RoleCodes.RoleNameStudent);

        // Act
        var result = await controller.SetEndExam("P000001", lanThu: 1);

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockExam.Verify(
            e => e.SubmitAttemptAsync(It.IsAny<PhongThi>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ViewExam_HocVienCoTinhXemDiemHocVienKhac_TraVe403ForbidVaKhongTruyVanDapAn()
    {
        // Arrange
        var mockExam = new Mock<IExamService>();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = BuildCourse();
        var phong = BuildExam(lop);

        mockExam.Setup(e => e.FindExamWithDetailsAsync("P000001", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phong);
        mockCourse.Setup(c => c.CanManageCourse(lop, "U000003")).Returns(false);
        mockCourse.Setup(c => c.IsEnrolledStudent(lop, "U000003")).Returns(true);

        var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000003", roleClaim: RoleCodes.RoleNameStudent);

        // Act: Học viên U000003 cố xem điểm của U000005
        var result = await controller.ViewExam("P000001", lanThu: 1, studentId: "U000005");

        // Assert
        Assert.IsType<ForbidResult>(result);
        mockCourse.Verify(
            c => c.FindUserByIdAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
        mockExam.Verify(
            e => e.GetUserAnswersForExamAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
