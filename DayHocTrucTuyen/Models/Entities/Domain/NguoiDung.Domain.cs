using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace DayHocTrucTuyen.Models.Entities;

public static class RoleCodes
{
    public const string Admin = "01";
    public const string GiaoVien = "02";
    public const string HocSinh = "03";

    public const string RoleNameAdmin = "Admin";
    public const string RoleNameTeacher = "Teacher";
    public const string RoleNameStudent = "Student";

    public static string ToRoleClaimValue(string? maLoai) => maLoai switch
    {
        Admin => RoleNameAdmin,
        GiaoVien => RoleNameTeacher,
        _ => RoleNameStudent
    };

    public static bool MatchesRole(string? maLoai, string? tenLoai, string requiredRole)
    {
        if (string.IsNullOrWhiteSpace(requiredRole))
            return false;

        var normalized = requiredRole.Trim();
        return normalized.Equals(maLoai, StringComparison.OrdinalIgnoreCase)
            || normalized.Equals(tenLoai, StringComparison.OrdinalIgnoreCase)
            || (maLoai == Admin && (normalized.Equals("Admin", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Quản trị viên", StringComparison.OrdinalIgnoreCase)))
            || (maLoai == GiaoVien && (normalized.Equals("Teacher", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Giáo viên", StringComparison.OrdinalIgnoreCase) || normalized.Equals("GiaoVien", StringComparison.OrdinalIgnoreCase)))
            || (maLoai == HocSinh && (normalized.Equals("Student", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Học sinh", StringComparison.OrdinalIgnoreCase) || normalized.Equals("HocSinh", StringComparison.OrdinalIgnoreCase)));
    }
}

public partial class NguoiDung
{
    public string HoTen => string.IsNullOrWhiteSpace(HoLot) ? Ten.Trim() : $"{HoLot.Trim()} {Ten.Trim()}";

    public int? Tuoi
    {
        get
        {
            if (!NgaySinh.HasValue) return null;
            var today = DateTime.Today;
            var age = today.Year - NgaySinh.Value.Year;
            if (NgaySinh.Value.Date > today.AddYears(-age)) age--;
            return Math.Max(0, age);
        }
    }

    public bool LaAdmin => MaLoai == RoleCodes.Admin;
    public bool LaGiaoVien => MaLoai == RoleCodes.GiaoVien;
    public bool LaHocSinh => MaLoai == RoleCodes.HocSinh;

    private static readonly PasswordHasher<NguoiDung> Hasher = new();

    /// <summary>
    /// Hàm băm MD5 cũ — chỉ giữ lại để đối chiếu các tài khoản legacy trong quá trình Lazy Re-hash.
    /// Không dùng để tạo mật khẩu mới.
    /// </summary>
    public static string MaHoaMatKhauMd5(string rawPassword)
    {
        ArgumentNullException.ThrowIfNull(rawPassword);
        var inputBytes = Encoding.UTF8.GetBytes(rawPassword);
        var hashBytes = MD5.HashData(inputBytes);
        return Convert.ToHexStringLower(hashBytes);
    }

    public static bool LaHashMd5Cu(string? storedHash) =>
        !string.IsNullOrEmpty(storedHash)
        && storedHash.Length == 32
        && storedHash.All(Uri.IsHexDigit);

    /// <summary>
    /// Băm mật khẩu mới bằng ASP.NET Core Identity PasswordHasher (PBKDF2-HMAC-SHA512 kèm Salt 128-bit ngẫu nhiên).
    /// </summary>
    public void DatMatKhauMoi(string rawPassword)
    {
        ArgumentNullException.ThrowIfNull(rawPassword);
        MatKhau = Hasher.HashPassword(this, rawPassword);
    }

    public bool KiemTraMatKhau(string rawPassword) =>
        KiemTraMatKhau(rawPassword, out _);

    /// <summary>
    /// Kiểm tra mật khẩu hỗ trợ cả hash PBKDF2 mới và MD5 legacy.
    /// Nếu đăng nhập thành công bằng MD5 cũ hoặc thuật toán PBKDF2 cũ, <paramref name="canRehash"/> = true để nâng cấp âm thầm.
    /// </summary>
    public bool KiemTraMatKhau(string rawPassword, out bool canRehash)
    {
        canRehash = false;
        if (string.IsNullOrEmpty(rawPassword) || string.IsNullOrEmpty(MatKhau))
            return false;

        if (LaHashMd5Cu(MatKhau))
        {
            var matched = string.Equals(MatKhau, MaHoaMatKhauMd5(rawPassword), StringComparison.OrdinalIgnoreCase);
            if (matched)
                canRehash = true;
            return matched;
        }

        try
        {
            var result = Hasher.VerifyHashedPassword(this, MatKhau, rawPassword);
            if (result == PasswordVerificationResult.Success)
                return true;

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                canRehash = true;
                return true;
            }

            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra người dùng có đang sở hữu gói nâng cấp (Vip/SVip/Premium) còn thời hạn hay không.
    /// </summary>
    public bool DangCoGoiNangCapHieuLuc(DateTime? taiThoiDiem = null)
    {
        if (TrangThaiNangCap?.MaGoiNavigation == null)
            return false;

        var now = taiThoiDiem ?? DateTime.Now;
        var ngayHetHan = TrangThaiNangCap.NgayDangKy.AddMonths(TrangThaiNangCap.MaGoiNavigation.HieuLuc);
        return ngayHetHan > now;
    }

    public DateTime? NgayHetHanGoiNangCap()
    {
        if (TrangThaiNangCap?.MaGoiNavigation == null)
            return null;

        return TrangThaiNangCap.NgayDangKy.AddMonths(TrangThaiNangCap.MaGoiNavigation.HieuLuc);
    }

    /// <summary>
    /// Trả về class CSS khung viền Avatar đặc quyền theo gói nâng cấp còn hiệu lực.
    /// </summary>
    public string LayKhungAvatarCssClass(DateTime? taiThoiDiem = null)
    {
        if (!DangCoGoiNangCapHieuLuc(taiThoiDiem))
            return string.Empty;

        var maGoi = TrangThaiNangCap!.MaGoi.Trim().ToUpperInvariant();
        return maGoi switch
        {
            "PRE" or "PREMIUM" => "frame-pre",
            "SVIP" => "frame-svip",
            "VIP" => "frame-vip",
            _ => string.Empty
        };
    }

    /// <summary>
    /// Giới hạn dung lượng tệp tải lên (MB) theo gói tài khoản: Thường 10MB, Vip/SVip 50MB, Premium 100MB.
    /// </summary>
    public int LayGioiHanUploadMb(DateTime? taiThoiDiem = null)
    {
        if (!DangCoGoiNangCapHieuLuc(taiThoiDiem))
            return 10;

        var maGoi = TrangThaiNangCap!.MaGoi.Trim().ToUpperInvariant();
        return maGoi is "PRE" or "PREMIUM" ? 100 : 50;
    }

    public string LayUrlAvatar() =>
        string.IsNullOrWhiteSpace(ImgAvt) ? "/images/default-avatar.svg" : ImgAvt;

    public string LayUrlAnhBia() =>
        string.IsNullOrWhiteSpace(ImgBg) ? "/images/default-cover.svg" : ImgBg;

    public static string DinhDangTienTe(decimal soTien) =>
        string.Format(new CultureInfo("vi-VN"), "{0:N0} VNĐ", soTien);
}
