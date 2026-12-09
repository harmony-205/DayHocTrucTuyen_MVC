using System.Security.Claims;
using System.Security.Cryptography;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DayHocTrucTuyen.Controllers;

[Route("account")]
public class AccountController : Controller
{
    private const string ResetTokenCachePrefix = "pwd_reset:";

    private readonly DayHocTrucTuyenContext _context;
    private readonly IMemoryCache _cache;
    private readonly IEmailService _emailService;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly IConfiguration _configuration;

    public AccountController(
        DayHocTrucTuyenContext context,
        IMemoryCache cache,
        IEmailService emailService,
        IGoogleAuthService googleAuthService,
        IConfiguration configuration)
    {
        _context = context;
        _cache = cache;
        _emailService = emailService;
        _googleAuthService = googleAuthService;
        _configuration = configuration;
    }

    private void PopulateGoogleConfig()
    {
        var isConfigured = _googleAuthService.IsConfigured();
        var clientId = _configuration["GoogleAuth:ClientId"] ?? string.Empty;

        ViewData["GoogleClientId"] = isConfigured ? clientId : string.Empty;
        ViewData["IsGoogleConfigured"] = isConfigured;
        ViewData["GoogleUserInfoEndpoint"] = _configuration["GoogleAuth:UserInfoEndpoint"]
            ?? "https://www.googleapis.com/oauth2/v3/userinfo";
    }

    private async Task SignInUserAsync(NguoiDung user, bool isPersistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNd),
            new(ClaimTypes.Name, user.Ten),
            new(ClaimTypes.GivenName, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, RoleCodes.ToRoleClaimValue(user.MaLoai))
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var authProps = new AuthenticationProperties
        {
            IsPersistent = isPersistent,
            ExpiresUtc = isPersistent ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProps);
    }

    private string ResolveSafeReturnUrl(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url != null && Url.IsLocalUrl(returnUrl))
            return returnUrl;

        return "/";
    }

    // ==================== 1. ĐĂNG NHẬP (MÀN 1) ====================

    [HttpGet("getLogin")]
    [HttpGet("login")]
    public IActionResult GetLogin(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Redirect(ResolveSafeReturnUrl(returnUrl));

        PopulateGoogleConfig();
        return View(new LoginVM { ReturnUrl = returnUrl });
    }

    [HttpPost("getLogin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GetLogin(LoginVM model)
    {
        PopulateGoogleConfig();
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null || !user.KiemTraMatKhau(model.MatKhau, out var canRehash))
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
            return View(model);
        }

        if (!user.TrangThai)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ quản trị viên.");
            return View(model);
        }

        // Lazy Re-hash: tự động nâng cấp mật khẩu từ MD5 cũ sang PBKDF2 có salt ngay khi đăng nhập thành công
        if (canRehash)
        {
            user.DatMatKhauMoi(model.MatKhau);
            await _context.SaveChangesAsync();
        }

        await SignInUserAsync(user, model.RememberMe);
        return Redirect(ResolveSafeReturnUrl(model.ReturnUrl));
    }

    // ==================== ĐĂNG NHẬP GOOGLE OAUTH 2.0 (XÁC MINH PHÍA SERVER) ====================

    [HttpPost("loginWithGoogle")]
    public async Task<IActionResult> LoginWithGoogle([FromForm] GoogleLoginRequestVM? formModel)
    {
        var verification = await _googleAuthService.VerifyTokenAsync(formModel?.AccessToken, formModel?.IdToken);
        if (!verification.Success || verification.Profile == null)
        {
            return Unauthorized(new { success = false, message = verification.ErrorMessage });
        }

        var profile = verification.Profile;
        var reqEmail = profile.Email.Trim().ToLowerInvariant();

        var user = await _context.NguoiDungs
            .Include(u => u.MaLoaiNavigation)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == reqEmail);

        if (user != null)
        {
            if (!user.TrangThai)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    success = false,
                    message = "Tài khoản này đang bị khóa bởi quản trị viên."
                });
            }

            if (string.IsNullOrWhiteSpace(user.ImgAvt) && !string.IsNullOrWhiteSpace(profile.ImgAvt))
            {
                user.ImgAvt = profile.ImgAvt;
                await _context.SaveChangesAsync();
            }
        }
        else
        {
            var newMaNd = await _context.SinhMaNguoiDungMoiAsync();
            var randomPass = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
            user = new NguoiDung
            {
                MaNd = newMaNd,
                MaLoai = RoleCodes.HocSinh,
                HoLot = profile.HoLot,
                Ten = profile.Ten ?? reqEmail.Split('@')[0],
                Email = reqEmail,
                ImgAvt = profile.ImgAvt,
                TrangThai = true,
                NgayTao = DateTime.Now,
                BiDanh = newMaNd
            };
            user.DatMatKhauMoi(randomPass);

            _context.NguoiDungs.Add(user);
            _context.ViNguoiDungs.Add(new ViNguoiDung
            {
                MaNd = newMaNd,
                SoDu = 0m,
                NgayMo = DateTime.Now,
                TrangThai = true
            });
            await _context.SaveChangesAsync();
        }

        await SignInUserAsync(user, isPersistent: true);
        return Json(new { success = true, redirectUrl = ResolveSafeReturnUrl(formModel?.ReturnUrl) });
    }

    // ==================== 2. ĐĂNG KÝ TÀI KHOẢN (MÀN 2) ====================

    [HttpGet("createAccount")]
    [HttpGet("register")]
    public IActionResult CreateAccount()
    {
        if (User.Identity?.IsAuthenticated == true)
            return Redirect("/");

        return View(new RegisterVM());
    }

    [HttpPost("createAccount")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(RegisterVM model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var exists = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được đăng ký trên hệ thống.");
            return View(model);
        }

        var newMaNd = await _context.SinhMaNguoiDungMoiAsync();
        var now = DateTime.Now;
        var user = new NguoiDung
        {
            MaNd = newMaNd,
            MaLoai = RoleCodes.HocSinh,
            HoLot = string.IsNullOrWhiteSpace(model.HoLot) ? null : model.HoLot.Trim(),
            Ten = model.Ten.Trim(),
            Email = normalizedEmail,
            TrangThai = true,
            NgayTao = now,
            BiDanh = newMaNd
        };
        user.DatMatKhauMoi(model.MatKhau);

        _context.NguoiDungs.Add(user);
        _context.ViNguoiDungs.Add(new ViNguoiDung
        {
            MaNd = newMaNd,
            SoDu = 0m,
            NgayMo = now,
            TrangThai = true
        });
        await _context.SaveChangesAsync();

        await SignInUserAsync(user, isPersistent: false);
        TempData["WelcomeMessage"] = $"Chào mừng {user.HoTen}! Bạn có thể vào mục Sự kiện để nhận quà tặng chào mừng thành viên mới.";
        return Redirect("/");
    }

    [HttpGet("ktEmail")]
    [HttpPost("ktEmail")]
    public async Task<IActionResult> KtEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Json(new { exists = false });

        var normalized = email.Trim().ToLowerInvariant();
        var exists = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == normalized);
        return Json(new { exists });
    }

    // ==================== 3. QUÊN MẬT KHẨU & ĐẶT LẠI MẬT KHẨU (MÀN 3) ====================

    [HttpGet("forgotPassword")]
    [HttpGet("getForgotPassword")]
    public IActionResult ForgotPassword()
    {
        PopulateGoogleConfig();
        return View(new ForgotPasswordVM());
    }

    [HttpPost("getForgotPassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GetForgotPassword(ForgotPasswordVM model)
    {
        PopulateGoogleConfig();
        if (!ModelState.IsValid)
            return View("ForgotPassword", model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        if (user == null)
        {
            ModelState.AddModelError(nameof(model.Email), "Không tìm thấy tài khoản nào khớp với email này.");
            return View("ForgotPassword", model);
        }

        var expiryMinutes = int.TryParse(_configuration["SmtpSettings:ResetTokenExpiryMinutes"], out var mins) ? mins : 30;
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        _cache.Set(ResetTokenCachePrefix + token, user.MaNd, TimeSpan.FromMinutes(expiryMinutes));

        var relativeLink = $"/account/resetpassword/{token}";
        var fullLink = Request != null && Request.Host.HasValue
            ? $"{Request.Scheme}://{Request.Host}{relativeLink}"
            : relativeLink;

        var htmlBody = $@"
            <h3>Khôi phục mật khẩu - Dạy Học Trực Tuyến</h3>
            <p>Xin chào <strong>{user.HoTen}</strong>,</p>
            <p>Bạn vừa yêu cầu đặt lại mật khẩu. Nhấn vào liên kết bên dưới (có hiệu lực trong {expiryMinutes} phút):</p>
            <p><a href=""{fullLink}"">{fullLink}</a></p>
            <p>Nếu bạn không thực hiện yêu cầu này, hãy bỏ qua email này.</p>";

        var sendResult = await _emailService.SendHtmlEmailAsync(user.Email, "Đặt lại mật khẩu - Dạy Học Trực Tuyến", htmlBody);

        if (sendResult.SentViaSmtp)
        {
            ViewData["SuccessMessage"] = $"Đã gửi liên kết đặt lại mật khẩu tới {user.Email}. Liên kết có hiệu lực trong {expiryMinutes} phút.";
        }
        else if (sendResult.UsedDevFallback)
        {
            ViewData["DevResetLink"] = relativeLink;
            ViewData["SuccessMessage"] = $"[Chế độ Development] Token đã được tạo (hiệu lực {expiryMinutes} phút). Do chưa cấu hình Gmail SMTP thật, bạn có thể nhấn trực tiếp vào liên kết bên dưới để kiểm thử:";
        }
        else
        {
            ModelState.AddModelError(string.Empty, sendResult.Message);
        }

        return View("ForgotPassword", model);
    }

    [HttpGet("resetpassword/{token}")]
    public IActionResult ResetPassword(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || !_cache.TryGetValue(ResetTokenCachePrefix + token, out string? maNd) || string.IsNullOrWhiteSpace(maNd))
        {
            ViewData["InvalidToken"] = true;
            return View(new ResetPasswordVM { Token = token ?? string.Empty });
        }

        return View(new ResetPasswordVM { Token = token });
    }

    [HttpPost("setResetPassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetResetPassword(ResetPasswordVM model)
    {
        if (!ModelState.IsValid)
            return View("ResetPassword", model);

        var cacheKey = ResetTokenCachePrefix + model.Token;
        if (!_cache.TryGetValue(cacheKey, out string? maNd) || string.IsNullOrWhiteSpace(maNd))
        {
            ViewData["InvalidToken"] = true;
            ModelState.AddModelError(string.Empty, "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (30 phút).");
            return View("ResetPassword", model);
        }

        var user = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.MaNd == maNd);
        if (user == null)
        {
            ViewData["InvalidToken"] = true;
            return View("ResetPassword", model);
        }

        user.DatMatKhauMoi(model.MatKhauMoi);
        await _context.SaveChangesAsync();
        _cache.Remove(cacheKey);

        TempData["AuthSuccess"] = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới ngay bây giờ.";
        return Redirect("/account/getLogin");
    }

    // ==================== ĐỔI MẬT KHẨU, ĐĂNG XUẤT & 403 ACCESS DENIED ====================

    [Authorize]
    [HttpPost("changePass")]
    public async Task<IActionResult> ChangePass([FromForm] ChangePasswordVM model)
    {
        if (!ModelState.IsValid)
        {
            var err = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Dữ liệu không hợp lệ.";
            return Json(new { success = false, message = err });
        }

        var maNd = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.MaNd == maNd);
        if (user == null)
            return Json(new { success = false, message = "Không tìm thấy tài khoản." });

        if (!user.KiemTraMatKhau(model.MatKhauHienTai))
            return Json(new { success = false, message = "Mật khẩu hiện tại không chính xác." });

        user.DatMatKhauMoi(model.MatKhauMoi);
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đổi mật khẩu thành công." });
    }

    [HttpGet("LogOut")]
    [HttpPost("LogOut")]
    public async Task<IActionResult> LogOut()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }

    [HttpGet("accessDenied")]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["ReturnUrl"] = returnUrl;
        ViewData["PageTitle"] = "Không có quyền truy cập (403)";
        return View();
    }
}
