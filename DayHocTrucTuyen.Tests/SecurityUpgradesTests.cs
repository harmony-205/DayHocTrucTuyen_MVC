using System.Net;
using System.Security.Claims;
using System.Text;
using DayHocTrucTuyen.Controllers;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DayHocTrucTuyen.Tests;

public class SecurityUpgradesTests
{
    private const string TestClientId = "test-client-12345.apps.googleusercontent.com";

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

    private sealed class CapturingAuthService : IAuthenticationService
    {
        public ClaimsPrincipal? SignedInPrincipal { get; private set; }
        public int SignInCallCount { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignInCallCount++;
            SignedInPrincipal = principal;
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responder(request));
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private static IConfiguration CreateGoogleConfig(string? clientId = TestClientId) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["GoogleAuth:ClientId"] = clientId,
            ["GoogleAuth:TokenInfoEndpoint"] = "https://oauth2.googleapis.com/tokeninfo",
            ["GoogleAuth:UserInfoEndpoint"] = "https://www.googleapis.com/oauth2/v3/userinfo"
        }).Build();

    private static (DefaultHttpContext HttpCtx, CapturingAuthService AuthSvc) CreateHttpContextWithAuth()
    {
        var authSvc = new CapturingAuthService();
        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(authSvc);
        var httpCtx = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        return (httpCtx, authSvc);
    }

    // ==================== 1. PBKDF2 + SALT + LAZY RE-HASH ====================

    [Fact]
    public void DatMatKhauMoi_SuDungPbkdf2CoSaltNgauNhien()
    {
        var u1 = new NguoiDung { MaNd = "U1", Ten = "A", Email = "a@t.com" };
        var u2 = new NguoiDung { MaNd = "U2", Ten = "B", Email = "b@t.com" };

        u1.DatMatKhauMoi("123456");
        u2.DatMatKhauMoi("123456");

        Assert.False(NguoiDung.LaHashMd5Cu(u1.MatKhau));
        Assert.NotEqual(u1.MatKhau, u2.MatKhau); // Salt khác nhau dù cùng mật khẩu gốc
        Assert.True(u1.KiemTraMatKhau("123456", out var rehash1));
        Assert.False(rehash1);
        Assert.False(u1.KiemTraMatKhau("sai-mat-khau", out _));
    }

    [Fact]
    public void ContextModel_CotMatKhauDaMoRongLen255()
    {
        using var ctx = CreateDb();
        var prop = ctx.Model.FindEntityType(typeof(NguoiDung))!.FindProperty(nameof(NguoiDung.MatKhau))!;
        Assert.Equal(255, prop.GetMaxLength());
    }

    [Fact]
    public async Task GetLogin_TaiKhoanMd5Cu_TuDongLazyRehashSangPbkdf2()
    {
        using var ctx = CreateDb();
        var legacyMd5 = NguoiDung.MaHoaMatKhauMd5("123456");
        ctx.NguoiDungs.Add(new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.Admin,
            Ten = "Việt",
            Email = "admin@test.com",
            MatKhau = legacyMd5,
            TrangThai = true
        });
        await ctx.SaveChangesAsync();

        var (httpCtx, authSvc) = CreateHttpContextWithAuth();
        var controller = new AccountController(
            ctx,
            new MemoryCache(new MemoryCacheOptions()),
            new FakeDevEmailService(),
            new FakeUnconfiguredGoogleAuthService(),
            CreateGoogleConfig())
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx }
        };

        var result = await controller.GetLogin(new LoginVM { Email = "admin@test.com", MatKhau = "123456" });

        Assert.IsType<RedirectResult>(result);
        Assert.Equal(1, authSvc.SignInCallCount);

        var reloaded = await ctx.NguoiDungs.FindAsync("U000001");
        Assert.NotEqual(legacyMd5, reloaded!.MatKhau);
        Assert.False(NguoiDung.LaHashMd5Cu(reloaded.MatKhau));
        Assert.True(reloaded.MatKhau.Length > 64);
        Assert.True(reloaded.KiemTraMatKhau("123456", out var needRehashAgain));
        Assert.False(needRehashAgain);
    }

    // ==================== 2. CHẶN GIẢ MẠO EMAIL GOOGLE LOGIN ====================

    [Fact]
    public async Task LoginWithGoogle_KhongCoTokenHoacTokenGia_TraVe401VaKhongCapCookieAdmin()
    {
        using var ctx = CreateDb();
        ctx.NguoiDungs.Add(new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.Admin,
            Ten = "Việt",
            Email = "duongvietkp2005@gmail.com",
            MatKhau = "hash",
            TrangThai = true
        });
        await ctx.SaveChangesAsync();

        // Giả lập Google từ chối token giả mạo (HTTP 400 Invalid Token)
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"error_description":"Invalid Value"}""", Encoding.UTF8, "application/json")
        });
        var googleSvc = new GoogleAuthService(new StubHttpClientFactory(handler), CreateGoogleConfig(), NullLogger<GoogleAuthService>.Instance);

        var (httpCtx, authSvc) = CreateHttpContextWithAuth();
        // Kẻ tấn công cố tình nhồi query ?email=duongvietkp2005@gmail.com nhưng token giả
        httpCtx.Request.QueryString = new QueryString("?email=duongvietkp2005@gmail.com");

        var controller = new AccountController(
            ctx,
            new MemoryCache(new MemoryCacheOptions()),
            new FakeDevEmailService(),
            googleSvc,
            CreateGoogleConfig())
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx }
        };

        // 1) Không có token -> 401
        var resEmpty = await controller.LoginWithGoogle(new GoogleLoginRequestVM { AccessToken = null, IdToken = null });
        Assert.IsType<UnauthorizedObjectResult>(resEmpty);
        Assert.Equal(0, authSvc.SignInCallCount);

        // 2) Token giả -> 401
        var resFake = await controller.LoginWithGoogle(new GoogleLoginRequestVM { AccessToken = "forged-token-abc" });
        Assert.IsType<UnauthorizedObjectResult>(resFake);
        Assert.Equal(0, authSvc.SignInCallCount);
    }

    [Fact]
    public async Task GoogleAuthService_TokenThuocAppKhacSaiAud_BiTuChoi()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"aud":"other-malicious-app.apps.googleusercontent.com","email":"victim@gmail.com","email_verified":"true"}
                """, Encoding.UTF8, "application/json")
        });

        var svc = new GoogleAuthService(new StubHttpClientFactory(handler), CreateGoogleConfig(), NullLogger<GoogleAuthService>.Instance);
        var res = await svc.VerifyTokenAsync(accessToken: "valid-token-of-other-app", idToken: null);

        Assert.False(res.Success);
        Assert.Null(res.Profile);
        Assert.Contains("aud", res.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GoogleAuthService_EmailChuaXacMinh_BiTuChoi()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            if (req.RequestUri!.AbsoluteUri.Contains("tokeninfo"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$"""{"aud":"{{TestClientId}}"}""", Encoding.UTF8, "application/json")
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"email":"unverified@gmail.com","email_verified":false,"name":"Test"}""", Encoding.UTF8, "application/json")
            };
        });

        var svc = new GoogleAuthService(new StubHttpClientFactory(handler), CreateGoogleConfig(), NullLogger<GoogleAuthService>.Instance);
        var res = await svc.VerifyTokenAsync(accessToken: "token-unverified", idToken: null);

        Assert.False(res.Success);
        Assert.Null(res.Profile);
    }

    [Fact]
    public async Task LoginWithGoogle_TokenHopLe_ChiTinEmailTuGoogleVaBoQuaEmailGiaMao()
    {
        using var ctx = CreateDb();
        ctx.NguoiDungs.Add(new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.Admin,
            Ten = "Việt",
            Email = "duongvietkp2005@gmail.com",
            MatKhau = "hash",
            TrangThai = true
        });
        await ctx.SaveChangesAsync();

        // Máy chủ Google xác nhận access_token thuộc đúng TestClientId và của real.student@gmail.com
        var handler = new StubHttpMessageHandler(req =>
        {
            if (req.RequestUri!.AbsoluteUri.Contains("tokeninfo"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$"""{"aud":"{{TestClientId}}","expires_in":"3599"}""", Encoding.UTF8, "application/json")
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    {"email":"real.student@gmail.com","email_verified":true,"family_name":"Nguyễn Văn","given_name":"An","picture":"https://example.com/avt.png"}
                    """, Encoding.UTF8, "application/json")
            };
        });

        var googleSvc = new GoogleAuthService(new StubHttpClientFactory(handler), CreateGoogleConfig(), NullLogger<GoogleAuthService>.Instance);
        var (httpCtx, authSvc) = CreateHttpContextWithAuth();
        // Kẻ tấn công thử đính kèm email Admin vào query string nhằm giả mạo
        httpCtx.Request.QueryString = new QueryString("?email=duongvietkp2005@gmail.com");

        var controller = new AccountController(
            ctx,
            new MemoryCache(new MemoryCacheOptions()),
            new FakeDevEmailService(),
            googleSvc,
            CreateGoogleConfig())
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx }
        };

        var result = await controller.LoginWithGoogle(new GoogleLoginRequestVM { AccessToken = "real-google-token" });

        Assert.IsType<JsonResult>(result);
        Assert.Equal(1, authSvc.SignInCallCount);
        Assert.Equal("real.student@gmail.com", authSvc.SignedInPrincipal!.FindFirstValue(ClaimTypes.Email));
        Assert.Equal(RoleCodes.RoleNameStudent, authSvc.SignedInPrincipal!.FindFirstValue(ClaimTypes.Role));
        Assert.NotEqual("U000001", authSvc.SignedInPrincipal!.FindFirstValue(ClaimTypes.NameIdentifier));

        // Xác nhận tài khoản tự tạo mới có mật khẩu ngẫu nhiên băm bằng PBKDF2 (không phải MD5)
        var created = await ctx.NguoiDungs.FirstAsync(u => u.Email == "real.student@gmail.com");
        Assert.False(NguoiDung.LaHashMd5Cu(created.MatKhau));
        Assert.True(await ctx.ViNguoiDungs.AnyAsync(v => v.MaNd == created.MaNd));
    }
}
