using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DayHocTrucTuyen.Tests;

/// <summary>
/// Unit Test chuẩn AAA ([Fact] + [Theory] + Boundary Testing + Moq phụ thuộc)
/// cho nghiệp vụ cốt lõi trong ExamService, CourseService và ExamQuestionParser.
/// </summary>
public class ExamAndCourseBusinessLogicTests
{
    private static DayHocTrucTuyenContext CreateEmptyContext()
    {
        var opts = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"BizTests_{Guid.NewGuid():N}")
            .Options;
        return new DayHocTrucTuyenContext(opts);
    }

    private static LopHoc CreateSampleCourse() => new()
    {
        MaLop = "L000010",
        MaNd = "U000002",
        TenLop = "Lập trình .NET 9",
        BiDanh = "dotnet-9",
        GiaTien = 100_000m,
        TrangThai = true,
        HocSinhThuocLops = new List<HocSinhThuocLop>
        {
            new() { MaLop = "L000010", MaNd = "U000003", NgayThamGia = new DateTime(2026, 5, 1) }
        }
    };

    // ==================== 1. XẾP LOẠI ĐIỂM THI (THEORY + BOUNDARY TESTING) ====================

    [Theory]
    [InlineData(10.0, "Giỏi")]
    [InlineData(8.5, "Giỏi")]
    [InlineData(8.49, "Khá")]
    [InlineData(7.0, "Khá")]
    [InlineData(6.99, "Trung bình")]
    [InlineData(5.5, "Trung bình")]
    [InlineData(5.49, "Yếu")]
    [InlineData(0.0, "Yếu")]
    public void XepLoaiDiem_DiemHopLeTaiCacMocBien_TraVeXepLoaiDung(double diem, string expected)
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var service = new ExamService(ctx, mockCourse.Object, mockClock.Object);

        // Act
        var actual = service.XepLoaiDiem(diem);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-5.0)]
    [InlineData(10.01)]
    [InlineData(15.0)]
    public void XepLoaiDiem_DiemNgoaiKhoang0Den10_NemNgoaiLeArgumentOutOfRange(double diem)
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var service = new ExamService(ctx, mockCourse.Object, mockClock.Object);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => service.XepLoaiDiem(diem));
    }

    // ==================== 2. CHIA DOANH THU KHÓA HỌC 90/10 & QUYỀN TRUY CẬP LỚP ====================

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(60000, 54000, 6000)]
    [InlineData(120000, 108000, 12000)]
    [InlineData(99999, 89999, 10000)]
    public void TinhChiaDoanhThu_GiaTienHopLe_ChiaDungTyLe90Va10(
        decimal giaTien,
        decimal expectedGiaoVien,
        decimal expectedHeThong)
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var courseService = new CourseService(ctx);

        // Act
        var (giaoVienNhan, heThongGiu) = courseService.TinhChiaDoanhThu(giaTien);

        // Assert
        Assert.Equal(expectedGiaoVien, giaoVienNhan);
        Assert.Equal(expectedHeThong, heThongGiu);
        Assert.Equal(giaTien, giaoVienNhan + heThongGiu);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-50000)]
    public void TinhChiaDoanhThu_GiaTienAm_NemNgoaiLeArgumentOutOfRange(decimal giaTien)
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var courseService = new CourseService(ctx);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => courseService.TinhChiaDoanhThu(giaTien));
    }

    [Theory]
    [InlineData("U000002", true, false)]  // Giáo viên chủ lớp: được quản lý, KHÔNG được làm bài
    [InlineData("U000004", false, false)] // Giáo viên lớp khác: không quản lý, không làm bài
    [InlineData("U000003", false, true)]  // Học viên đã tham gia lớp: không quản lý, ĐƯỢC làm bài
    [InlineData("U000005", false, false)] // Học viên ngoài lớp: không quản lý, không làm bài
    [InlineData("", false, false)]        // Mã rỗng
    [InlineData(null, false, false)]      // Mã null
    public void QuyenTrenLopHoc_MaTranNguoiDung_KiemTraDungChuLopVaHocVien(
        string? maNd,
        bool expectedCanManage,
        bool expectedCanTakeExam)
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var courseService = new CourseService(ctx);
        var lop = CreateSampleCourse();

        // Act
        var canManage = courseService.CanManageCourse(lop, maNd);
        var canTakeExam = courseService.CanTakeExamInCourse(lop, maNd);

        // Assert
        Assert.Equal(expectedCanManage, canManage);
        Assert.Equal(expectedCanTakeExam, canTakeExam);
    }

    // ==================== 3. SERVICE CÓ PHỤ THUỘC MOCK (IDateTimeProvider & ICourseService) ====================

    [Fact]
    public void CalculateAttemptDeadline_ThoiLuongKetThucTruocNgayDong_TraVeHanCaNhan()
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var service = new ExamService(ctx, new Mock<ICourseService>().Object, new Mock<IDateTimeProvider>().Object);
        var phong = new PhongThi
        {
            MaPhong = "P000001",
            ThoiLuong = 30,
            NgayDong = new DateTime(2026, 6, 1, 12, 0, 0)
        };
        var attempt = new ThoiGianLamBai { BatDau = new DateTime(2026, 6, 1, 10, 0, 0) };

        // Act
        var deadline = service.CalculateAttemptDeadline(phong, attempt);

        // Assert
        Assert.Equal(new DateTime(2026, 6, 1, 10, 30, 0), deadline);
    }

    [Fact]
    public void CalculateAttemptDeadline_ThoiLuongVuotQuaNgayDong_CatTaiNgayDong()
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var service = new ExamService(ctx, new Mock<ICourseService>().Object, new Mock<IDateTimeProvider>().Object);
        var ngayDong = new DateTime(2026, 6, 1, 10, 15, 0);
        var phong = new PhongThi
        {
            MaPhong = "P000001",
            ThoiLuong = 45,
            NgayDong = ngayDong
        };
        var attempt = new ThoiGianLamBai { BatDau = new DateTime(2026, 6, 1, 10, 0, 0) };

        // Act
        var deadline = service.CalculateAttemptDeadline(phong, attempt);

        // Assert
        Assert.Equal(ngayDong, deadline);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_TruocGioMoPhongThi_TraVeLoiVaSuDungClockDaMock()
    {
        // Arrange
        using var ctx = CreateEmptyContext();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var fixedNow = new DateTime(2026, 6, 1, 7, 59, 59); // Trước NgayMo đúng 1 giây
        mockClock.Setup(c => c.Now).Returns(fixedNow);

        var service = new ExamService(ctx, mockCourse.Object, mockClock.Object);
        var lop = CreateSampleCourse();
        var phong = new PhongThi
        {
            MaPhong = "P000001",
            MaLop = lop.MaLop,
            MaLopNavigation = lop,
            TenPhong = "Kiểm tra 15 phút",
            NgayMo = new DateTime(2026, 6, 1, 8, 0, 0),
            NgayDong = new DateTime(2026, 6, 1, 9, 0, 0),
            ThoiLuong = 15,
            LuotThi = 1,
            CauHoiThis = new List<CauHoiThi>
            {
                new() { Stt = 1, MaPhong = "P000001", CauHoi = "1+1=?", DapAn = "A" }
            }
        };

        // Act
        var result = await service.StartOrResumeAttemptAsync(phong, "U000003", matKhau: null);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains("chưa mở", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        mockClock.Verify(c => c.Now, Times.Once);
    }

    [Fact]
    public async Task ToggleStudentBanAsync_NguoiDungKhongThuocLop_TraVeFalseVaKhongGoiClockUtcNow()
    {
        // Arrange: kiểm chứng Mock ICourseService chặn thao tác cấm thi người ngoài lớp
        using var ctx = CreateEmptyContext();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var lop = CreateSampleCourse();
        var phong = new PhongThi
        {
            MaPhong = "P000001",
            MaLop = lop.MaLop,
            MaLopNavigation = lop,
            TenPhong = "Bài thi giữa kỳ"
        };

        mockCourse.Setup(c => c.IsEnrolledStudent(lop, "U999999")).Returns(false);

        var service = new ExamService(ctx, mockCourse.Object, mockClock.Object);

        // Act
        var result = await service.ToggleStudentBanAsync(phong, new ToggleBanInputVM
        {
            MaPhong = "P000001",
            MaNd = "U999999",
            LyDo = "Gian lận"
        });

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains("không phải là học viên", result.Message, StringComparison.OrdinalIgnoreCase);
        mockCourse.Verify(c => c.IsEnrolledStudent(lop, "U999999"), Times.Once);
        mockClock.Verify(c => c.UtcNow, Times.Never);
    }

    // ==================== 4. PARSER CÂU HỎI PHÒNG THI ====================

    [Fact]
    public void ExamQuestionParser_ComposeVaParse_GiuNguyenDeVa4PhuongAnABCD()
    {
        // Arrange
        const string stem = "Giao thức nào mã hóa truyền tải HTTP?";

        // Act
        var composed = ExamQuestionParser.Compose(stem, "FTP", "HTTPS", "SMTP", "DNS");
        var (parsedStem, options) = ExamQuestionParser.Parse(composed);

        // Assert
        Assert.Equal(stem, parsedStem);
        Assert.Equal(4, options.Count);
        Assert.Equal("A", options[0].Key);
        Assert.Equal("HTTPS", options[1].Text);
        Assert.Equal("D", options[3].Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExamQuestionParser_ParseChuoiRongHoacNull_TraVeChuoiRongVaDanhSachRong(string? raw)
    {
        // Arrange & Act
        var (stem, options) = ExamQuestionParser.Parse(raw);

        // Assert
        Assert.Equal(string.Empty, stem);
        Assert.Empty(options);
    }
}
