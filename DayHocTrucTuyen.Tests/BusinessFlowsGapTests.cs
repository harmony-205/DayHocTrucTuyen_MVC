using System.Security.Claims;
using DayHocTrucTuyen.Areas.Admin.Controllers;
using DayHocTrucTuyen.Areas.Courses.Controllers;
using CourseRoomController = DayHocTrucTuyen.Areas.Courses.Controllers.RoomController;
using DayHocTrucTuyen.Controllers;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Admin;
using DayHocTrucTuyen.ViewModels.Auth;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Moq;

namespace DayHocTrucTuyen.Tests;

/// <summary>
/// Bộ Unit Test bổ sung các ca nghiệp vụ biên & ngoại lệ quan trọng trên cả 6 luồng chính
/// được đặc tả trong CLAUDE.md và docs/TEST_CASES.md (chuẩn AAA, F.I.R.S.T, xUnit + Moq).
/// </summary>
public class BusinessFlowsGapTests
{
    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private sealed class FakeAuthService : IAuthenticationService
    {
        public bool SignedIn { get; private set; }
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignedIn = true;
            return Task.CompletedTask;
        }
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }

    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public FakeWebHostEnvironment()
        {
            var root = Path.Combine(Path.GetTempPath(), "DayHocTrucTuyen_GapTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            ContentRootPath = root;
            WebRootPath = Path.Combine(root, "wwwroot");
            Directory.CreateDirectory(WebRootPath);
        }
        public string ApplicationName { get; set; } = "DayHocTrucTuyen.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static DayHocTrucTuyenContext CreateContext()
    {
        var opts = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"BusinessGapTests_{Guid.NewGuid():N}")
            .Options;
        var ctx = new DayHocTrucTuyenContext(opts);
        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );
        ctx.SaveChanges();
        return ctx;
    }

    private static FakeAuthService AttachContext(
        Controller controller,
        string? maNd = null,
        string? roleClaim = null,
        bool ajax = true)
    {
        var authService = new FakeAuthService();
        var services = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(authService)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        if (ajax)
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
        return authService;
    }

    private static IConfiguration EmptyConfig() => new ConfigurationBuilder().Build();

    // ==================== LUỒNG 1: XÁC THỰC & QUÊN MẬT KHẨU ====================

    [Fact]
    public async Task CreateAccount_EmailMoiHopLe_TaoNguoiDungHocSinhPbkdf2VaMoVi0Dong()
    {
        // Arrange
        using var ctx = CreateContext();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new AccountController(
            ctx,
            cache,
            new FakeDevEmailService(),
            new FakeUnconfiguredGoogleAuthService(),
            EmptyConfig());
        var auth = AttachContext(controller, ajax: false);

        var model = new RegisterVM
        {
            HoLot = "Trần Minh",
            Ten = "Khang",
            Email = "Khang.New@Example.com",
            MatKhau = "MatKhau@123",
            NhapLaiMatKhau = "MatKhau@123"
        };

        // Act
        var result = await controller.CreateAccount(model);

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/", redirect.Url);
        Assert.True(auth.SignedIn);

        var created = await ctx.NguoiDungs.Include(u => u.ViNguoiDung)
            .FirstOrDefaultAsync(u => u.Email == "khang.new@example.com");
        Assert.NotNull(created);
        Assert.Equal(RoleCodes.HocSinh, created!.MaLoai);
        Assert.True(created.TrangThai);
        Assert.False(NguoiDung.LaHashMd5Cu(created.MatKhau));
        Assert.True(created.KiemTraMatKhau("MatKhau@123"));
        Assert.NotNull(created.ViNguoiDung);
        Assert.Equal(0m, created.ViNguoiDung!.SoDu);
    }

    [Fact]
    public async Task CreateAccount_EmailDaTonTai_TuChoiVaKhongTaoBanGhiMoi()
    {
        // Arrange
        using var ctx = CreateContext();
        var existing = new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.HocSinh,
            Ten = "Cũ",
            Email = "dup@example.com",
            TrangThai = true
        };
        existing.DatMatKhauMoi("123456");
        ctx.NguoiDungs.Add(existing);
        await ctx.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new AccountController(
            ctx, cache, new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), EmptyConfig());
        var auth = AttachContext(controller, ajax: false);

        // Act
        var result = await controller.CreateAccount(new RegisterVM
        {
            HoLot = "Nguyễn",
            Ten = "Mới",
            Email = "DUP@example.com",
            MatKhau = "123456",
            NhapLaiMatKhau = "123456"
        });

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.False(auth.SignedIn);
        Assert.Equal(1, await ctx.NguoiDungs.CountAsync());
    }

    [Theory]
    [InlineData(false, "123456")]     // Tài khoản bị khóa dù nhập đúng mật khẩu
    [InlineData(true, "SaiMatKhau")]  // Tài khoản hoạt động nhưng sai mật khẩu
    public async Task GetLogin_TaiKhoanBiKhoaHoacSaiMatKhau_TuChoiDangNhap(bool trangThai, string inputPassword)
    {
        // Arrange
        using var ctx = CreateContext();
        var user = new NguoiDung
        {
            MaNd = "U000010",
            MaLoai = RoleCodes.HocSinh,
            Ten = "An",
            Email = "an@example.com",
            TrangThai = trangThai
        };
        user.DatMatKhauMoi("123456");
        ctx.NguoiDungs.Add(user);
        await ctx.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new AccountController(
            ctx, cache, new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), EmptyConfig());
        var auth = AttachContext(controller, ajax: false);

        // Act
        var result = await controller.GetLogin(new LoginVM
        {
            Email = "an@example.com",
            MatKhau = inputPassword
        });

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.False(auth.SignedIn);
    }

    [Fact]
    public async Task ChangePass_SaiMatKhauCuTraFalse_DungMatKhauCuCapNhatHashMoi()
    {
        // Arrange
        using var ctx = CreateContext();
        var user = new NguoiDung
        {
            MaNd = "U000011",
            MaLoai = RoleCodes.HocSinh,
            Ten = "Bình",
            Email = "binh@example.com",
            TrangThai = true
        };
        user.DatMatKhauMoi("OldPass123");
        ctx.NguoiDungs.Add(user);
        await ctx.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new AccountController(
            ctx, cache, new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), EmptyConfig());
        AttachContext(controller, "U000011", RoleCodes.RoleNameStudent, ajax: true);

        // Act 1: Sai mật khẩu cũ
        var wrongRes = await controller.ChangePass(new ChangePasswordVM
        {
            MatKhauHienTai = "WrongPass",
            MatKhauMoi = "NewPass456",
            NhapLaiMatKhauMoi = "NewPass456"
        });
        var wrongJson = Assert.IsType<JsonResult>(wrongRes);
        Assert.False((bool)wrongJson.Value!.GetType().GetProperty("success")!.GetValue(wrongJson.Value)!);

        // Act 2: Đúng mật khẩu cũ
        var okRes = await controller.ChangePass(new ChangePasswordVM
        {
            MatKhauHienTai = "OldPass123",
            MatKhauMoi = "NewPass456",
            NhapLaiMatKhauMoi = "NewPass456"
        });
        var okJson = Assert.IsType<JsonResult>(okRes);

        // Assert
        Assert.True((bool)okJson.Value!.GetType().GetProperty("success")!.GetValue(okJson.Value)!);
        var updated = await ctx.NguoiDungs.FirstAsync(u => u.MaNd == "U000011");
        Assert.True(updated.KiemTraMatKhau("NewPass456"));
        Assert.False(updated.KiemTraMatKhau("OldPass123"));
    }

    [Fact]
    public async Task SetResetPassword_TokenHetHanHoacSai_KhongCapNhatMatKhau()
    {
        // Arrange
        using var ctx = CreateContext();
        var user = new NguoiDung
        {
            MaNd = "U000012",
            MaLoai = RoleCodes.HocSinh,
            Ten = "Chi",
            Email = "chi@example.com",
            TrangThai = true
        };
        user.DatMatKhauMoi("KeepOld123");
        var originalHash = user.MatKhau;
        ctx.NguoiDungs.Add(user);
        await ctx.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new AccountController(
            ctx, cache, new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), EmptyConfig());
        AttachContext(controller, ajax: false);

        // Act: Token không tồn tại / đã hết hạn trong IMemoryCache
        var result = await controller.SetResetPassword(new ResetPasswordVM
        {
            Token = "expired-or-forged-token",
            MatKhauMoi = "Hacked999",
            NhapLaiMatKhauMoi = "Hacked999"
        });

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("ResetPassword", viewResult.ViewName);
        Assert.Equal(true, controller.ViewData["InvalidToken"]);
        var unchanged = await ctx.NguoiDungs.AsNoTracking().FirstAsync(u => u.MaNd == "U000012");
        Assert.Equal(originalHash, unchanged.MatKhau);
    }

    // ==================== LUỒNG 2: ADMIN TỪ CHỐI PHÊ DUYỆT GIÁO VIÊN ====================

    [Fact]
    public async Task AdminSetApprove_TuChoiThieuLyDoTra400_CoLyDoChuyenTrangThai2VaGiuVaiTroHocSinh()
    {
        // Arrange
        using var ctx = CreateContext();
        ctx.NguoiDungs.Add(new NguoiDung
        {
            MaNd = "U000020",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Lê",
            Ten = "Học Viên",
            Email = "hs20@example.com",
            MatKhau = "x",
            TrangThai = true
        });
        ctx.PheDuyets.Add(new PheDuyet
        {
            MaNd = "U000020",
            NgayDangKy = DateTime.Now,
            TrangThai = 0
        });
        await ctx.SaveChangesAsync();

        var mockPerm = new Mock<IPermissionService>();
        var controller = new UserController(ctx, mockPerm.Object);
        AttachContext(controller, "U000001", RoleCodes.RoleNameAdmin, ajax: true);

        // Act 1: Từ chối nhưng bỏ trống lý do -> 400 BadRequest
        var missingReasonRes = await controller.SetApprove(new ApproveTeacherRequestVM
        {
            MaNd = "U000020",
            Approve = false,
            GhiChu = "   "
        });
        Assert.IsType<BadRequestObjectResult>(missingReasonRes);

        // Act 2: Từ chối kèm lý do rõ ràng -> TrangThai = 2, giữ vai trò Học sinh, gửi thông báo
        var rejectRes = await controller.SetApprove(new ApproveTeacherRequestVM
        {
            MaNd = "U000020",
            Approve = false,
            GhiChu = "Thiếu chứng chỉ chuyên môn"
        });
        Assert.IsType<JsonResult>(rejectRes);

        // Act 3: Gọi xử lý lại hồ sơ đã từ chối -> 400 BadRequest chống xử lý trùng
        var repeatRes = await controller.SetApprove(new ApproveTeacherRequestVM
        {
            MaNd = "U000020",
            Approve = true
        });
        Assert.IsType<BadRequestObjectResult>(repeatRes);

        // Assert
        var pd = await ctx.PheDuyets.Include(p => p.MaNdNavigation).FirstAsync(p => p.MaNd == "U000020");
        Assert.Equal(2, pd.TrangThai);
        Assert.Equal("Thiếu chứng chỉ chuyên môn", pd.GhiChu);
        Assert.Equal(RoleCodes.HocSinh, pd.MaNdNavigation.MaLoai);
        Assert.True(await ctx.ThongBaos.AnyAsync(t => t.MaNd == "U000020" && t.TieuDe.Contains("từ chối")));
        mockPerm.Verify(p => p.InvalidateUserCache(It.IsAny<string>()), Times.Never);
    }

    // ==================== LUỒNG 3: THAM GIA LỚP THIẾU TIỀN/BỊ KHÓA & RỜI LỚP ====================

    [Fact]
    public async Task SetJoinRoom_KhongDuSoDuHoacLopBiKhoa_TuChoiVaKhongThayDoiVi()
    {
        // Arrange
        using var ctx = CreateContext();
        ctx.NguoiDungs.AddRange(
            new NguoiDung { MaNd = "U000030", MaLoai = RoleCodes.GiaoVien, Ten = "GV", Email = "gv30@t.com", MatKhau = "x", TrangThai = true },
            new NguoiDung { MaNd = "U000031", MaLoai = RoleCodes.HocSinh, Ten = "HS", Email = "hs31@t.com", MatKhau = "x", TrangThai = true }
        );
        ctx.ViNguoiDungs.AddRange(
            new ViNguoiDung { MaNd = "U000030", SoDu = 50_000m, TrangThai = true },
            new ViNguoiDung { MaNd = "U000031", SoDu = 20_000m, TrangThai = true }
        );
        ctx.LopHocs.AddRange(
            new LopHoc { MaLop = "L000030", MaNd = "U000030", TenLop = "Lớp Có Phí", BiDanh = "lop-co-phi", GiaTien = 100_000m, TrangThai = true },
            new LopHoc { MaLop = "L000031", MaNd = "U000030", TenLop = "Lớp Bị Khóa", BiDanh = "lop-bi-khoa", GiaTien = 0m, TrangThai = false }
        );
        await ctx.SaveChangesAsync();

        var controller = new CourseRoomController(ctx, new Mock<IPermissionService>().Object, new FakeWebHostEnvironment());
        AttachContext(controller, "U000031", RoleCodes.RoleNameStudent, ajax: true);

        // Act 1: Tham gia lớp 100k khi ví chỉ có 20k
        var poorRes = await controller.SetJoinRoom("L000030");
        // Act 2: Tham gia lớp đang bị khóa
        var lockedRes = await controller.SetJoinRoom("L000031");

        // Assert
        Assert.IsType<BadRequestObjectResult>(poorRes);
        Assert.IsType<BadRequestObjectResult>(lockedRes);
        Assert.Equal(20_000m, (await ctx.ViNguoiDungs.FirstAsync(v => v.MaNd == "U000031")).SoDu);
        Assert.Equal(50_000m, (await ctx.ViNguoiDungs.FirstAsync(v => v.MaNd == "U000030")).SoDu);
        Assert.Equal(0, await ctx.HocSinhThuocLops.CountAsync());
    }

    [Fact]
    public async Task SetLeaveRoom_HocVienRoiLopThanhCong_ChuLopKhongTheTuRoiLop()
    {
        // Arrange
        using var ctx = CreateContext();
        ctx.NguoiDungs.AddRange(
            new NguoiDung { MaNd = "U000032", MaLoai = RoleCodes.GiaoVien, Ten = "GV", Email = "gv32@t.com", MatKhau = "x", TrangThai = true },
            new NguoiDung { MaNd = "U000033", MaLoai = RoleCodes.HocSinh, Ten = "HS", Email = "hs33@t.com", MatKhau = "x", TrangThai = true }
        );
        ctx.LopHocs.Add(new LopHoc
        {
            MaLop = "L000032",
            MaNd = "U000032",
            TenLop = "C# Cơ Bản",
            BiDanh = "csharp-cb",
            GiaTien = 0m,
            TrangThai = true
        });
        ctx.HocSinhThuocLops.Add(new HocSinhThuocLop { MaLop = "L000032", MaNd = "U000033", NgayThamGia = DateTime.Now });
        await ctx.SaveChangesAsync();

        var perm = new Mock<IPermissionService>().Object;
        var env = new FakeWebHostEnvironment();

        // Act 1: Chủ lớp cố tự rời lớp của mình -> BadRequest
        var ownerCtrl = new CourseRoomController(ctx, perm, env);
        AttachContext(ownerCtrl, "U000032", RoleCodes.RoleNameTeacher, ajax: true);
        var ownerLeave = await ownerCtrl.SetLeaveRoom("L000032");
        Assert.IsType<BadRequestObjectResult>(ownerLeave);

        // Act 2: Học viên rời lớp -> Thành công và xóa bản ghi HocSinhThuocLop
        var studentCtrl = new CourseRoomController(ctx, perm, env);
        AttachContext(studentCtrl, "U000033", RoleCodes.RoleNameStudent, ajax: true);
        var studentLeave = await studentCtrl.SetLeaveRoom("L000032");

        // Assert
        Assert.IsType<JsonResult>(studentLeave);
        Assert.False(await ctx.HocSinhThuocLops.AnyAsync(h => h.MaLop == "L000032" && h.MaNd == "U000033"));
    }

    // ==================== LUỒNG 4: ADMIN XÁC NHẬN CHUYỂN TIỀN RÚT ====================

    [Fact]
    public async Task AdminSetGiveMoney_ChapThuanChuyenTien_ChuyenTrangThai1KhongHoanTienVaChongDuyetTrung()
    {
        // Arrange
        using var ctx = CreateContext();
        var reqTime = new DateTime(2026, 6, 15, 10, 30, 0);
        ctx.NguoiDungs.Add(new NguoiDung
        {
            MaNd = "U000040",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Trần",
            Ten = "Giảng Viên",
            Email = "gv40@t.com",
            MatKhau = "x",
            TrangThai = true
        });
        ctx.ViNguoiDungs.Add(new ViNguoiDung { MaNd = "U000040", SoDu = 100_000m, TrangThai = true });
        ctx.YeuCauThanhToans.Add(new YeuCauThanhToan
        {
            MaNd = "U000040",
            ThoiGian = reqTime,
            LoaiThanhToan = "MoMo",
            SoTaiKhoan = "0901234567",
            SoTien = 50_000m,
            TrangThai = 0
        });
        await ctx.SaveChangesAsync();

        var controller = new UserController(ctx, new Mock<IPermissionService>().Object);
        AttachContext(controller, "U000001", RoleCodes.RoleNameAdmin, ajax: true);

        // Act 1: Chấp thuận đã chuyển tiền
        var approveRes = await controller.SetGiveMoney(new GiveMoneyActionVM
        {
            MaNd = "U000040",
            ThoiGian = reqTime.ToString("O"),
            Approve = true,
            GhiChu = "Đã chuyển khoản mã GD #999"
        });
        Assert.IsType<JsonResult>(approveRes);

        // Act 2: Cố tình từ chối lại yêu cầu đã duyệt -> 400 BadRequest (không hoàn tiền 2 lần)
        var duplicateRes = await controller.SetGiveMoney(new GiveMoneyActionVM
        {
            MaNd = "U000040",
            ThoiGian = reqTime.ToString("O"),
            Approve = false,
            GhiChu = "Thử hoàn tiền sau khi đã chuyển"
        });
        Assert.IsType<BadRequestObjectResult>(duplicateRes);

        // Assert: Số dư ví giữ nguyên 100.000đ (vì đã tạm trừ từ bước gửi yêu cầu), TrangThai = 1
        var req = await ctx.YeuCauThanhToans.FirstAsync(y => y.MaNd == "U000040");
        var vi = await ctx.ViNguoiDungs.FirstAsync(v => v.MaNd == "U000040");
        Assert.Equal(1, req.TrangThai);
        Assert.Equal(100_000m, vi.SoDu);
        Assert.True(await ctx.ThongBaos.AnyAsync(t => t.MaNd == "U000040" && t.TieuDe.Contains("thành công")));
    }

    // ==================== LUỒNG 5: ĐỦ 4 ĐIỀU KIỆN VÀO THI, RESUME & HẾT GIỜ LƯU ĐÁP ÁN ====================

    [Theory]
    [InlineData("banned", "cấm thi")]
    [InlineData("closed", "đã đóng")]
    [InlineData("wrongPassword", "Mật khẩu")]
    [InlineData("exhaustedAttempts", "sử dụng hết")]
    [InlineData("emptyQuestions", "chưa có câu hỏi")]
    public async Task StartOrResumeAttemptAsync_ViPham4DieuKienVaoThi_ChanDungTungLyDo(
        string scenario,
        string expectedMessageFragment)
    {
        // Arrange
        using var ctx = CreateContext();
        var mockCourse = new Mock<ICourseService>();
        var mockClock = new Mock<IDateTimeProvider>();
        var now = new DateTime(2026, 6, 10, 10, 0, 0);
        mockClock.Setup(c => c.Now).Returns(now);

        var lop = new LopHoc { MaLop = "L000050", MaNd = "U000002", TenLop = "Web", TrangThai = true };
        var phong = new PhongThi
        {
            MaPhong = "P000050",
            MaLop = lop.MaLop,
            MaLopNavigation = lop,
            TenPhong = "Đề kiểm tra",
            MatKhau = scenario == "wrongPassword" ? "PASS123" : null,
            NgayMo = now.AddHours(-2),
            NgayDong = scenario == "closed" ? now.AddMinutes(-1) : now.AddHours(2),
            ThoiLuong = 30,
            LuotThi = 1,
            CauHoiThis = scenario == "emptyQuestions"
                ? new List<CauHoiThi>()
                : new List<CauHoiThi> { new() { Stt = 1, MaPhong = "P000050", CauHoi = "Q1", DapAn = "A" } }
        };

        if (scenario == "banned")
            phong.BiCamThis.Add(new BiCamThi { MaPhong = "P000050", MaNd = "U000003", LyDo = "Gian lận" });

        if (scenario == "exhaustedAttempts")
            phong.ThoiGianLamBais.Add(new ThoiGianLamBai
            {
                MaPhong = "P000050",
                MaNd = "U000003",
                LanThu = 1,
                BatDau = now.AddMinutes(-40),
                KetThuc = now.AddMinutes(-15)
            });

        var service = new ExamService(ctx, mockCourse.Object, mockClock.Object);

        // Act
        var result = await service.StartOrResumeAttemptAsync(phong, "U000003", matKhau: "WRONG");

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains(expectedMessageFragment, result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await ctx.ThoiGianLamBais.CountAsync());
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_ConLuotDangLamChuaHetHan_ChoPhepTiepTucKhongTaoLuotMoi()
    {
        // Arrange
        using var ctx = CreateContext();
        var mockClock = new Mock<IDateTimeProvider>();
        var now = new DateTime(2026, 6, 10, 10, 10, 0);
        mockClock.Setup(c => c.Now).Returns(now);

        var lop = new LopHoc { MaLop = "L000051", MaNd = "U000002", TenLop = "Web", TrangThai = true };
        var phong = new PhongThi
        {
            MaPhong = "P000051",
            MaLop = lop.MaLop,
            MaLopNavigation = lop,
            TenPhong = "Giữa kỳ",
            NgayMo = now.AddHours(-1),
            NgayDong = now.AddHours(2),
            ThoiLuong = 30,
            LuotThi = 1,
            CauHoiThis = new List<CauHoiThi> { new() { Stt = 1, MaPhong = "P000051", CauHoi = "Q1", DapAn = "A" } },
            ThoiGianLamBais = new List<ThoiGianLamBai>
            {
                new() { MaPhong = "P000051", MaNd = "U000003", LanThu = 1, BatDau = now.AddMinutes(-10), KetThuc = null }
            }
        };

        var service = new ExamService(ctx, new Mock<ICourseService>().Object, mockClock.Object);

        // Act
        var result = await service.StartOrResumeAttemptAsync(phong, "U000003", matKhau: null);

        // Assert
        Assert.True(result.Succeeded);
        Assert.True(result.Resumed);
        Assert.Equal(1, result.LanThu);
        Assert.Equal(0, await ctx.ThoiGianLamBais.CountAsync());
    }

    [Fact]
    public async Task SaveAnswerAsync_QuaHanNopBai_TuDongChotKetThucVaTraExpired()
    {
        // Arrange
        using var ctx = CreateContext();
        var start = new DateTime(2026, 6, 10, 9, 0, 0);
        var deadline = start.AddMinutes(30); // 09:30:00
        var mockClock = new Mock<IDateTimeProvider>();
        mockClock.Setup(c => c.Now).Returns(deadline.AddSeconds(20)); // Quá hạn grace period 15 giây

        var lop = new LopHoc { MaLop = "L000052", MaNd = "U000002", TenLop = "Web", TrangThai = true };
        var attempt = new ThoiGianLamBai
        {
            MaPhong = "P000052",
            MaNd = "U000003",
            LanThu = 1,
            BatDau = start,
            KetThuc = null
        };
        var phong = new PhongThi
        {
            MaPhong = "P000052",
            MaLop = lop.MaLop,
            MaLopNavigation = lop,
            TenPhong = "Cuối kỳ",
            NgayMo = start.AddHours(-1),
            NgayDong = start.AddHours(3),
            ThoiLuong = 30,
            LuotThi = 1,
            CauHoiThis = new List<CauHoiThi> { new() { Stt = 1, MaPhong = "P000052", CauHoi = "Q1", DapAn = "A" } },
            ThoiGianLamBais = new List<ThoiGianLamBai> { attempt }
        };

        var service = new ExamService(ctx, new Mock<ICourseService>().Object, mockClock.Object);

        // Act
        var result = await service.SaveAnswerAsync(phong, "U000003", new SaveAnswerInputVM
        {
            MaPhong = "P000052",
            LanThu = 1,
            Stt = 1,
            DapAn = "A"
        });

        // Assert
        Assert.False(result.Succeeded);
        Assert.True(result.Expired);
        Assert.Equal(deadline, attempt.KetThuc);
        Assert.Equal(0, await ctx.CauTraLois.CountAsync());
    }

    // ==================== LUỒNG 6: KHÓA BÌNH LUẬN BÀI ĐĂNG & ROW-LEVEL SECURITY ====================

    [Fact]
    public async Task SetTrangThaiPostVaCreateComment_HocVienKhacBiTra403_ChuLopKhoaBaiChanBinhLuanMoi()
    {
        // Arrange
        using var ctx = CreateContext();
        ctx.NguoiDungs.AddRange(
            new NguoiDung { MaNd = "U000060", MaLoai = RoleCodes.GiaoVien, Ten = "Chủ Lớp", Email = "gv60@t.com", MatKhau = "x", TrangThai = true },
            new NguoiDung { MaNd = "U000061", MaLoai = RoleCodes.HocSinh, Ten = "HS A", Email = "hs61@t.com", MatKhau = "x", TrangThai = true },
            new NguoiDung { MaNd = "U000062", MaLoai = RoleCodes.HocSinh, Ten = "HS B", Email = "hs62@t.com", MatKhau = "x", TrangThai = true }
        );
        ctx.LopHocs.Add(new LopHoc
        {
            MaLop = "L000060",
            MaNd = "U000060",
            TenLop = "An Toàn Thông Tin",
            BiDanh = "attt",
            TrangThai = true
        });
        ctx.HocSinhThuocLops.AddRange(
            new HocSinhThuocLop { MaLop = "L000060", MaNd = "U000061", NgayThamGia = DateTime.Now },
            new HocSinhThuocLop { MaLop = "L000060", MaNd = "U000062", NgayThamGia = DateTime.Now }
        );
        ctx.BaiDangs.Add(new BaiDang
        {
            MaBai = "B000060",
            MaLop = "L000060",
            MaNd = "U000061", // HS A đăng bài
            ThoiGian = DateTime.Now,
            NoiDung = "Thảo luận tuần 1",
            TrangThai = true
        });
        await ctx.SaveChangesAsync();

        var env = new FakeWebHostEnvironment();

        // Act 1: HS B (không phải chủ bài, không phải chủ lớp) cố khóa bình luận bài của HS A -> 403 Forbid
        var otherStudentCtrl = new PostController(ctx, env);
        AttachContext(otherStudentCtrl, "U000062", RoleCodes.RoleNameStudent, ajax: true);
        var forbidLock = await otherStudentCtrl.SetTrangThaiPost("B000060");
        Assert.IsType<ForbidResult>(forbidLock);

        // Act 2: Chủ lớp khóa bình luận bài đăng -> Thành công (TrangThai = false)
        var ownerCtrl = new PostController(ctx, env);
        AttachContext(ownerCtrl, "U000060", RoleCodes.RoleNameTeacher, ajax: true);
        var lockOk = await ownerCtrl.SetTrangThaiPost("B000060");
        Assert.IsType<JsonResult>(lockOk);

        // Act 3: HS B gửi bình luận vào bài đã khóa -> BadRequest và không lưu vào CSDL
        var blockedComment = await otherStudentCtrl.CreateComment(new CreateCommentInputVM
        {
            MaBai = "B000060",
            NoiDung = "Bình luận sau khi khóa"
        });

        // Assert
        Assert.IsType<BadRequestObjectResult>(blockedComment);
        var post = await ctx.BaiDangs.AsNoTracking().FirstAsync(b => b.MaBai == "B000060");
        Assert.False(post.TrangThai);
        Assert.Equal(0, await ctx.BinhLuans.CountAsync());
    }
}
