using System.Security.Claims;
using System.Text;
using DayHocTrucTuyen.Controllers;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Auth;
using DayHocTrucTuyen.ViewModels.Profile;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace DayHocTrucTuyen.Tests;

public class ProfileAndUpgradeTests
{
    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "DayHocTrucTuyen";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public FakeWebHostEnvironment(string webRootPath)
        {
            WebRootPath = webRootPath;
            ContentRootPath = webRootPath;
        }
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object> _store = new();
        public IDictionary<string, object> LoadTempData(HttpContext context) => _store;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static DayHocTrucTuyenContext CreateSeededDb()
    {
        var ctx = new DayHocTrucTuyenContext(new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"ProfileUpgrade_{Guid.NewGuid():N}")
            .Options);

        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );

        ctx.GoiNangCaps.AddRange(
            new GoiNangCap { MaGoi = "VIP", TenGoi = "Vip", GiaTien = 10_000m, HieuLuc = 1, MoTa = "Khung Vip.|Upload 50MB." },
            new GoiNangCap { MaGoi = "SVIP", TenGoi = "SVip", GiaTien = 30_000m, HieuLuc = 6, MoTa = "Khung SVip.|Upload 50MB." },
            new GoiNangCap { MaGoi = "PRE", TenGoi = "Premium", GiaTien = 50_000m, HieuLuc = 12, MoTa = "Khung Pre.|Upload 100MB." }
        );

        var admin = new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.Admin,
            HoLot = "Dương Quốc",
            Ten = "Việt",
            Email = "admin@test.com",
            Sdt = "0356568538",
            GioiTinh = "Nam",
            NgaySinh = new DateTime(2005, 11, 21),
            BiDanh = "quoc-viet",
            TrangThai = true
        };
        admin.DatMatKhauMoi("123456");

        var teacher = new NguoiDung
        {
            MaNd = "U000002",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Linh",
            Ten = "Tuyết",
            Email = "teacher@test.com",
            Sdt = "0912345002",
            GioiTinh = "Nữ",
            NgaySinh = new DateTime(2000, 5, 12),
            BiDanh = "linh-tuyet",
            TrangThai = true
        };
        teacher.DatMatKhauMoi("123456");

        var student = new NguoiDung
        {
            MaNd = "U000003",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Ngô Minh",
            Ten = "Nguyệt",
            Email = "student@test.com",
            Sdt = "0912345003",
            GioiTinh = "Nữ",
            NgaySinh = new DateTime(2005, 8, 19),
            BiDanh = "minh-nguyet",
            TrangThai = true
        };
        student.DatMatKhauMoi("123456");

        ctx.NguoiDungs.AddRange(admin, teacher, student);
        ctx.ViNguoiDungs.AddRange(
            new ViNguoiDung { MaNd = "U000001", SoDu = 100_000m, TrangThai = true },
            new ViNguoiDung { MaNd = "U000002", SoDu = 5_000m, TrangThai = true },
            new ViNguoiDung { MaNd = "U000003", SoDu = 60_000m, TrangThai = true }
        );

        ctx.SaveChanges();
        return ctx;
    }

    private static ClaimsPrincipal CreateUserPrincipal(string maNd, string roleName)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, maNd),
            new Claim(ClaimTypes.Role, roleName)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    private static ProfileController CreateProfileController(
        DayHocTrucTuyenContext ctx,
        string currentUserId,
        string roleName,
        string? webRootPath = null,
        bool isAjax = false)
    {
        var httpContext = new DefaultHttpContext
        {
            User = CreateUserPrincipal(currentUserId, roleName)
        };
        if (isAjax)
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        }

        var env = new FakeWebHostEnvironment(webRootPath ?? Path.Combine(Path.GetTempPath(), $"dht_test_{Guid.NewGuid():N}"));
        return new ProfileController(ctx, env)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new FakeTempDataProvider())
        };
    }

    private static AccountController CreateAccountController(
        DayHocTrucTuyenContext ctx,
        string currentUserId,
        string roleName,
        bool isAjax = false)
    {
        var httpContext = new DefaultHttpContext
        {
            User = CreateUserPrincipal(currentUserId, roleName)
        };
        if (isAjax)
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        }

        return new AccountController(
            ctx,
            new MemoryCache(new MemoryCacheOptions()),
            new FakeDevEmailService(),
            new FakeUnconfiguredGoogleAuthService(),
            new ConfigurationBuilder().Build())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new FakeTempDataProvider())
        };
    }

    private static IFormFile CreateFakeImageFile(string fileName, string contentType, int byteLength = 64)
    {
        var bytes = Encoding.UTF8.GetBytes(new string('A', byteLength));
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // ==================== 1. MÀN 12: XEM HỒ SƠ & XEMTRANG ====================

    [Fact]
    public async Task Info_XemHoSoNguoiKhacBangBiDanh_GhiNhanLuotXemTrang()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);

        var result = await controller.Info("linh-tuyet") as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<ProfileInfoVM>(result!.Model);
        Assert.Equal("U000002", model.NguoiDung.MaNd);
        Assert.False(model.IsOwnProfile);
        Assert.Equal(1, model.Stats.TongLuotGheTham);

        var visit = await ctx.XemTrangs.SingleAsync();
        Assert.Equal("U000003", visit.NguoiXem);
        Assert.Equal("U000002", visit.NguoiDung);
    }

    [Fact]
    public async Task Info_XemHoSoChinhMinh_KhongGhiNhanXemTrang()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);

        var result = await controller.Info(null) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<ProfileInfoVM>(result!.Model);
        Assert.Equal("U000003", model.NguoiDung.MaNd);
        Assert.True(model.IsOwnProfile);
        Assert.Equal(0, await ctx.XemTrangs.CountAsync());
    }

    // ==================== 2. ROW-LEVEL SECURITY (CHỈ CHÍNH CHỦ ĐƯỢC SỬA HỒ SƠ) ====================

    [Fact]
    public async Task Edit_TruyCapTrangSuaHoSoNguoiKhac_TraVeForbid()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);

        var result = await controller.Edit("U000001");

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task SetUpdate_CoTinhGuiMaNdNguoiKhac_TraVeForbidVaKhongThayDoiDb()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);

        var result = await controller.SetUpdate(new ProfileEditVM
        {
            MaNd = "U000001", // Học sinh cố tình sửa hồ sơ Admin
            HoLot = "Hacker",
            Ten = "Attack",
            NgaySinh = new DateTime(2000, 1, 1),
            GioiTinh = "Nam",
            Sdt = "0999999999",
            MoTa = "Pwned"
        });

        Assert.IsType<ForbidResult>(result);
        var admin = await ctx.NguoiDungs.FindAsync("U000001");
        Assert.Equal("Việt", admin!.Ten);
        Assert.Equal("Dương Quốc", admin.HoLot);
    }

    [Fact]
    public async Task SetUpdate_ChinhChuCapNhatThongTin_ThanhCongVaChanBiDanhTrung()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);

        // 1. Thử đặt trùng bí danh của Giáo viên (linh-tuyet) -> phải báo lỗi ModelState
        var dupRes = await controller.SetUpdate(new ProfileEditVM
        {
            MaNd = "U000003",
            HoLot = "Ngô Minh",
            Ten = "Nguyệt",
            NgaySinh = new DateTime(2005, 8, 19),
            GioiTinh = "Nữ",
            Sdt = "0912345003",
            BiDanh = "linh-tuyet",
            MoTa = "Xin chào"
        });
        Assert.IsType<ViewResult>(dupRes);
        Assert.False(controller.ModelState.IsValid);

        // 2. Cập nhật hợp lệ -> lưu thành công và chuyển về trang hồ sơ
        controller.ModelState.Clear();
        var okRes = await controller.SetUpdate(new ProfileEditVM
        {
            MaNd = "U000003",
            HoLot = "Ngô Thị Minh",
            Ten = "Nguyệt",
            NgaySinh = new DateTime(2005, 8, 20),
            GioiTinh = "Nữ",
            Sdt = "0988777666",
            BiDanh = "minh-nguyet-2026",
            MoTa = "Học viên chăm chỉ"
        });

        var redirect = Assert.IsType<RedirectResult>(okRes);
        Assert.Equal("/profile/info/U000003", redirect.Url);

        var updated = await ctx.NguoiDungs.FindAsync("U000003");
        Assert.Equal("Ngô Thị Minh", updated!.HoLot);
        Assert.Equal("0988777666", updated.Sdt);
        Assert.Equal("minh-nguyet-2026", updated.BiDanh);
        Assert.Equal("Học viên chăm chỉ", updated.MoTa);
    }

    [Fact]
    public async Task SetAvtVaSetBg_CoTinhDoiAnhNguoiKhac_TraVeForbid()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent);
        var file = CreateFakeImageFile("avt.png", "image/png");

        var avtRes = await controller.SetAvt(file, maNd: "U000001");
        var bgRes = await controller.SetBg(file, maNd: "U000002");

        Assert.IsType<ForbidResult>(avtRes);
        Assert.IsType<ForbidResult>(bgRes);
    }

    [Fact]
    public async Task SetAvtVaSetBg_ChinhChuUploadHopLe_LuuFileVaCapNhatDb_ChanFileKhongPhaiAnh()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"dht_uploads_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var ctx = CreateSeededDb();
            var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent, tempRoot, isAjax: true);

            // File .exe phải bị từ chối
            var badFile = CreateFakeImageFile("malware.exe", "application/octet-stream");
            var badRes = await controller.SetAvt(badFile);
            Assert.IsType<BadRequestObjectResult>(badRes);

            // Upload avatar hợp lệ
            var avtFile = CreateFakeImageFile("avatar.png", "image/png");
            var avtRes = await controller.SetAvt(avtFile);
            Assert.IsType<JsonResult>(avtRes);

            // Upload cover hợp lệ
            var bgFile = CreateFakeImageFile("cover.jpg", "image/jpeg");
            var bgRes = await controller.SetBg(bgFile);
            Assert.IsType<JsonResult>(bgRes);

            var user = await ctx.NguoiDungs.FindAsync("U000003");
            Assert.StartsWith("/uploads/avatars/U000003_", user!.ImgAvt);
            Assert.StartsWith("/uploads/covers/U000003_", user.ImgBg);

            var avtPhysical = Path.Combine(tempRoot, user.ImgAvt!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            var bgPhysical = Path.Combine(tempRoot, user.ImgBg!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(avtPhysical));
            Assert.True(File.Exists(bgPhysical));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    // ==================== 3. THÍCH TRANG (ThichTrang) ====================

    [Fact]
    public async Task ToggleLike_ThichVaBoThichNguoiKhac_VaChanTuThichChinhMinh()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent, isAjax: true);

        // Tự thích chính mình -> BadRequest
        var selfLike = await controller.ToggleLike("U000003");
        Assert.IsType<BadRequestObjectResult>(selfLike);
        Assert.Equal(0, await ctx.ThichTrangs.CountAsync());

        // Thích trang của U000002 -> thêm 1 dòng ThichTrang
        var firstLike = await controller.ToggleLike("U000002") as JsonResult;
        Assert.NotNull(firstLike);
        Assert.Equal(1, await ctx.ThichTrangs.CountAsync(t => t.NguoiDung == "U000002" && t.NguoiThich == "U000003"));

        // Bấm lần 2 -> bỏ thích
        var unlike = await controller.ToggleLike("U000002") as JsonResult;
        Assert.NotNull(unlike);
        Assert.Equal(0, await ctx.ThichTrangs.CountAsync(t => t.NguoiDung == "U000002" && t.NguoiThich == "U000003"));
    }

    // ==================== 4. LUỒNG HỌC SINH ĐĂNG KÝ LÀM GIÁO VIÊN (PheDuyet) ====================

    [Fact]
    public async Task TeacherRegistrationFlow_HocSinhDangKy_KiemTra_Huy_XemLyDoTuChoiVaGuiLai()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateProfileController(ctx, "U000003", RoleCodes.RoleNameStudent, isAjax: true);

        // 1. Đăng ký lần đầu -> TrangThai = 0
        var regRes = await controller.RegisTeacher("Tôi có chứng chỉ IELTS 7.5") as JsonResult;
        Assert.NotNull(regRes);
        var pd = await ctx.PheDuyets.FindAsync("U000003");
        Assert.NotNull(pd);
        Assert.Equal(0, pd!.TrangThai);

        // 2. Kiểm tra trạng thái -> state = 0
        var stateRes = await controller.GetStateTeacher() as JsonResult;
        Assert.NotNull(stateRes);

        // 3. Hủy yêu cầu đang chờ duyệt -> xóa bản ghi PheDuyet
        var cancelRes = await controller.CancelTeacher() as JsonResult;
        Assert.NotNull(cancelRes);
        Assert.Null(await ctx.PheDuyets.FindAsync("U000003"));

        // 4. Giả lập bị Admin từ chối (TrangThai = 2) -> xem lý do & gửi lại hồ sơ
        ctx.PheDuyets.Add(new PheDuyet
        {
            MaNd = "U000003",
            NgayDangKy = DateTime.Now.AddDays(-1),
            TrangThai = 2,
            GhiChu = "Hồ sơ chưa đầy đủ minh chứng giảng dạy."
        });
        await ctx.SaveChangesAsync();

        var reasonRes = await controller.ViewReason() as JsonResult;
        Assert.NotNull(reasonRes);
        var reasonProp = reasonRes!.Value!.GetType().GetProperty("reason")?.GetValue(reasonRes.Value)?.ToString();
        Assert.Equal("Hồ sơ chưa đầy đủ minh chứng giảng dạy.", reasonProp);

        // Gửi lại sau khi bị từ chối -> chuyển lại TrangThai = 0
        await controller.RegisTeacher("Đã bổ sung đầy đủ minh chứng.");
        var resubmitted = await ctx.PheDuyets.FindAsync("U000003");
        Assert.Equal(0, resubmitted!.TrangThai);
        Assert.Equal("Đã bổ sung đầy đủ minh chứng.", resubmitted.GhiChu);
    }

    [Fact]
    public async Task TeacherRegistrationFlow_GiaoVienHoacAdminGoi_BiTuChoiForbid()
    {
        using var ctx = CreateSeededDb();
        var teacherCtrl = CreateProfileController(ctx, "U000002", RoleCodes.RoleNameTeacher, isAjax: true);
        var adminCtrl = CreateProfileController(ctx, "U000001", RoleCodes.RoleNameAdmin, isAjax: true);

        Assert.IsType<ForbidResult>(await teacherCtrl.RegisTeacher());
        Assert.IsType<ForbidResult>(await teacherCtrl.CancelTeacher());
        Assert.IsType<ForbidResult>(await adminCtrl.GetStateTeacher());
        Assert.IsType<ForbidResult>(await adminCtrl.ViewReason());
    }

    // ==================== 5. MÀN 11: ACCOUNT UPGRADE (Vip / SVip / Premium) ====================

    [Fact]
    public async Task Upgrade_Get_HienThiDayDu3GoiVaSoDuVi()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateAccountController(ctx, "U000003", RoleCodes.RoleNameStudent);

        var res = await controller.Upgrade() as ViewResult;

        Assert.NotNull(res);
        var vm = Assert.IsType<AccountUpgradeVM>(res!.Model);
        Assert.Equal(3, vm.DanhSachGoi.Count);
        Assert.Equal(new[] { "VIP", "SVIP", "PRE" }, vm.DanhSachGoi.Select(g => g.MaGoi).ToArray());
        Assert.Equal(60_000m, vm.SoDuVi);
    }

    [Fact]
    public async Task UpgradeWithWallet_DuSoDu_TruTienKichHoatGoiGhiLichSuVaThongBao()
    {
        using var ctx = CreateSeededDb();
        var controller = CreateAccountController(ctx, "U000003", RoleCodes.RoleNameStudent, isAjax: true);

        var res = await controller.UpgradeWithWallet("PRE") as JsonResult;
        Assert.NotNull(res);

        var vi = await ctx.ViNguoiDungs.FindAsync("U000003");
        Assert.Equal(10_000m, vi!.SoDu); // 60,000 - 50,000

        var user = await ctx.NguoiDungs
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstAsync(u => u.MaNd == "U000003");
        Assert.True(user.DangCoGoiNangCapHieuLuc());
        Assert.Equal("PRE", user.TrangThaiNangCap!.MaGoi);
        Assert.Equal("frame-pre", user.LayKhungAvatarCssClass());

        var tx = await ctx.LichSuGiaoDichs.SingleAsync(x => x.MaNd == "U000003");
        Assert.False(tx.ThuVao);
        Assert.Equal(50_000m, tx.SoTien);
        Assert.Equal(10_000m, tx.SoDu);
        Assert.Contains("Premium", tx.GhiChu);

        Assert.Equal(1, await ctx.ThongBaos.CountAsync(t => t.MaNd == "U000003" && t.LoaiTb == "UPGRADE"));
    }

    [Fact]
    public async Task UpgradeWithWallet_KhongDuSoDu_KhongTruTienVaKhongKichHoatGoi()
    {
        using var ctx = CreateSeededDb();
        // U000002 chỉ có 5,000 VNĐ, không đủ mua gói VIP (10,000 VNĐ)
        var controller = CreateAccountController(ctx, "U000002", RoleCodes.RoleNameTeacher, isAjax: true);

        var res = await controller.UpgradeWithWallet("VIP") as JsonResult;
        Assert.NotNull(res);
        var successProp = (bool)(res!.Value!.GetType().GetProperty("success")?.GetValue(res.Value) ?? true);
        Assert.False(successProp);

        var vi = await ctx.ViNguoiDungs.FindAsync("U000002");
        Assert.Equal(5_000m, vi!.SoDu);
        Assert.Null(await ctx.TrangThaiNangCaps.FindAsync("U000002"));
        Assert.Equal(0, await ctx.LichSuGiaoDichs.CountAsync(x => x.MaNd == "U000002"));
    }
}
