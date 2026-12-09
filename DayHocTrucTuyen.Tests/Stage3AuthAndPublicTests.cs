using System.Security.Claims;
using DayHocTrucTuyen.Controllers;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace DayHocTrucTuyen.Tests;

internal sealed class FakeDevEmailService : IEmailService
{
    public bool IsSmtpConfigured() => false;
    public Task<EmailSendResult> SendHtmlEmailAsync(string toEmail, string subject, string htmlBody) =>
        Task.FromResult(new EmailSendResult(false, true, "Dev fallback"));
}

internal sealed class FakeUnconfiguredGoogleAuthService : IGoogleAuthService
{
    public bool IsConfigured() => false;
    public Task<GoogleTokenVerificationResult> VerifyTokenAsync(string? accessToken, string? idToken, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GoogleTokenVerificationResult(false, null, "Token Google không hợp lệ."));
}

public class RolesAuthorizationHandlerTests
{
    private static DayHocTrucTuyenContext CreateContext()
    {
        var ctx = new DayHocTrucTuyenContext(new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );
        ctx.SaveChanges();
        return ctx;
    }

    private static ClaimsPrincipal CreatePrincipal(string maNd, string roleClaim)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, maNd),
            new Claim(ClaimTypes.Role, roleClaim)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    [Fact]
    public async Task AdminHoatDong_TruyCapAdmin_ThanhCong()
    {
        using var ctx = CreateContext();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U1", MaLoai = RoleCodes.Admin, Ten = "Admin", Email = "a@t.com", MatKhau = "x", TrangThai = true });
        await ctx.SaveChangesAsync();

        var handler = new RolesAuthorizationHandler(ctx);
        var req = new RolesAuthorizationRequirement(new[] { "Admin" });
        var authCtx = new AuthorizationHandlerContext(new[] { req }, CreatePrincipal("U1", "Admin"), null);

        await handler.HandleAsync(authCtx);
        Assert.True(authCtx.HasSucceeded);
    }

    [Fact]
    public async Task HocSinh_TruyCapAdmin_BiTuChoi()
    {
        using var ctx = CreateContext();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U2", MaLoai = RoleCodes.HocSinh, Ten = "HS", Email = "hs@t.com", MatKhau = "x", TrangThai = true });
        await ctx.SaveChangesAsync();

        var handler = new RolesAuthorizationHandler(ctx);
        var req = new RolesAuthorizationRequirement(new[] { "Admin" });
        var authCtx = new AuthorizationHandlerContext(new[] { req }, CreatePrincipal("U2", "Student"), null);

        await handler.HandleAsync(authCtx);
        Assert.True(authCtx.HasFailed);
    }

    [Fact]
    public async Task AdminBiKhoa_BiChanNgayLapTuc()
    {
        using var ctx = CreateContext();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U3", MaLoai = RoleCodes.Admin, Ten = "Locked", Email = "l@t.com", MatKhau = "x", TrangThai = false });
        await ctx.SaveChangesAsync();

        var handler = new RolesAuthorizationHandler(ctx);
        var req = new RolesAuthorizationRequirement(new[] { "Admin" });
        var authCtx = new AuthorizationHandlerContext(new[] { req }, CreatePrincipal("U3", "Admin"), null);

        await handler.HandleAsync(authCtx);
        Assert.True(authCtx.HasFailed);
    }

    [Fact]
    public async Task HocSinhDuocDuyetLenGiaoVienTrongDb_CoQuyenNgayKhongCanDangNhapLai()
    {
        using var ctx = CreateContext();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U4", MaLoai = RoleCodes.GiaoVien, Ten = "GV", Email = "gv@t.com", MatKhau = "x", TrangThai = true });
        await ctx.SaveChangesAsync();

        var handler = new RolesAuthorizationHandler(ctx);
        var req = new RolesAuthorizationRequirement(new[] { "Teacher" });
        // Cookie cũ vẫn giữ claim "Student", nhưng DB đã đổi sang MaLoai = "02" (Giáo viên)
        var authCtx = new AuthorizationHandlerContext(new[] { req }, CreatePrincipal("U4", "Student"), null);

        await handler.HandleAsync(authCtx);
        Assert.True(authCtx.HasSucceeded);
    }
}

public class Stage3ControllerTests
{
    private static DayHocTrucTuyenContext CreateDb()
    {
        var ctx = new DayHocTrucTuyenContext(new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );
        ctx.SaveChanges();
        return ctx;
    }

    [Fact]
    public async Task ForgotAndResetPassword_DevFallback_CapNhatMatKhauVaHuyToken()
    {
        using var ctx = CreateDb();
        var user = new NguoiDung
        {
            MaNd = "U000010",
            MaLoai = RoleCodes.HocSinh,
            Ten = "Test",
            Email = "reset@test.com",
            MatKhau = NguoiDung.MaHoaMatKhauMd5("oldpass"),
            TrangThai = true
        };
        ctx.NguoiDungs.Add(user);
        await ctx.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SmtpSettings:ResetTokenExpiryMinutes"] = "30"
        }).Build();

        var controller = new AccountController(ctx, cache, new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), config)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            TempData = new TempDataDictionary(new DefaultHttpContext(), new FakeTempDataProvider())
        };

        var forgotRes = await controller.GetForgotPassword(new ForgotPasswordVM { Email = "reset@test.com" }) as ViewResult;
        Assert.NotNull(forgotRes);
        var devLink = forgotRes!.ViewData["DevResetLink"]?.ToString();
        Assert.False(string.IsNullOrWhiteSpace(devLink));
        var token = devLink!.Split('/').Last();

        var resetRes = await controller.SetResetPassword(new ResetPasswordVM
        {
            Token = token,
            MatKhauMoi = "newpass123",
            NhapLaiMatKhauMoi = "newpass123"
        });
        Assert.IsType<RedirectResult>(resetRes);

        var updated = await ctx.NguoiDungs.FindAsync("U000010");
        Assert.True(updated!.KiemTraMatKhau("newpass123"));

        // Dùng lại token cũ phải bị báo không hợp lệ
        var reuseView = controller.ResetPassword(token) as ViewResult;
        Assert.Equal(true, reuseView!.ViewData["InvalidToken"]);
    }

    [Fact]
    public void AccessDenied_TraVeStatus403()
    {
        using var ctx = CreateDb();
        var httpContext = new DefaultHttpContext();
        var controller = new AccountController(ctx, new MemoryCache(new MemoryCacheOptions()), new FakeDevEmailService(), new FakeUnconfiguredGoogleAuthService(), new ConfigurationBuilder().Build())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var result = controller.AccessDenied("/admin/user/List");
        Assert.IsType<ViewResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, httpContext.Response.StatusCode);
    }

    [Fact]
    public async Task ClaimWelcomeGift_CongTienLanDauVaChanNhanLaiLanHai()
    {
        using var ctx = CreateDb();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U000099", MaLoai = RoleCodes.HocSinh, Ten = "New", Email = "new@t.com", MatKhau = "x", TrangThai = true });
        ctx.ViNguoiDungs.Add(new ViNguoiDung { MaNd = "U000099", SoDu = 0m, TrangThai = true });
        await ctx.SaveChangesAsync();

        var httpCtx = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "U000099") }, "Cookies"))
        };
        var controller = new DefaultController(ctx, new FakeDevEmailService())
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx }
        };

        var first = await controller.ClaimWelcomeGift() as JsonResult;
        Assert.NotNull(first);
        var vi = await ctx.ViNguoiDungs.FindAsync("U000099");
        Assert.InRange(vi!.SoDu, 100_000m, 200_000m);
        Assert.Equal(1, await ctx.LichSuGiaoDichs.CountAsync(x => x.MaNd == "U000099"));
        Assert.Equal(1, await ctx.ThongBaos.CountAsync(x => x.MaNd == "U000099"));

        var balanceAfterFirst = vi.SoDu;
        await controller.ClaimWelcomeGift();
        Assert.Equal(balanceAfterFirst, (await ctx.ViNguoiDungs.FindAsync("U000099"))!.SoDu);
    }

    [Fact]
    public async Task DefaultCourses_CoOffsetLimit_TraVeJsonPhanTrang()
    {
        using var ctx = CreateDb();
        ctx.NguoiDungs.Add(new NguoiDung { MaNd = "U1", MaLoai = RoleCodes.GiaoVien, Ten = "GV", Email = "g@t.com", MatKhau = "x", TrangThai = true });
        ctx.LopHocs.AddRange(
            new LopHoc { MaLop = "L1", MaNd = "U1", TenLop = "C# Cơ bản", BiDanh = "cs-1", GiaTien = 0, TrangThai = true },
            new LopHoc { MaLop = "L2", MaNd = "U1", TenLop = "ASP.NET 9", BiDanh = "asp-9", GiaTien = 50_000, TrangThai = true },
            new LopHoc { MaLop = "L3", MaNd = "U1", TenLop = "SQL Server", BiDanh = "sql-1", GiaTien = 0, TrangThai = true }
        );
        await ctx.SaveChangesAsync();

        var controller = new DefaultController(ctx, new FakeDevEmailService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var res = await controller.Courses(q: null, tag: null, offset: 0, limit: 2);
        var json = Assert.IsType<JsonResult>(res);
        Assert.NotNull(json.Value);
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object> _store = new();
        public IDictionary<string, object> LoadTempData(HttpContext context) => _store;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
