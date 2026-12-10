using System.ComponentModel.DataAnnotations;

namespace DayHocTrucTuyen.ViewModels.Auth;

public class LoginVM
{
    [Required(ErrorMessage = "Vui lòng nhập Email.")]
    [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Mật khẩu.")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterVM
{
    [StringLength(50, ErrorMessage = "Họ lót tối đa 50 ký tự.")]
    public string? HoLot { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập Tên.")]
    [StringLength(30, ErrorMessage = "Tên tối đa 30 ký tự.")]
    public string Ten { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Email.")]
    [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ.")]
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Mật khẩu.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    [DataType(DataType.Password)]
    public string NhapLaiMatKhau { get; set; } = string.Empty;
}

public class ForgotPasswordVM
{
    [Required(ErrorMessage = "Vui lòng nhập Email đã đăng ký.")]
    [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordVM
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự.")]
    [DataType(DataType.Password)]
    public string MatKhauMoi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới.")]
    [Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    [DataType(DataType.Password)]
    public string NhapLaiMatKhauMoi { get; set; } = string.Empty;
}

public class ChangePasswordVM
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    public string MatKhauHienTai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự.")]
    public string MatKhauMoi { get; set; } = string.Empty;

    [Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string NhapLaiMatKhauMoi { get; set; } = string.Empty;
}

public class GoogleLoginRequestVM
{
    public string? AccessToken { get; set; }
    public string? IdToken { get; set; }
    public string? ReturnUrl { get; set; }
}

public class AccountUpgradeVM
{
    public string MaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public decimal SoDuVi { get; set; }
    public string SoDuViFormatted { get; set; } = "0 VNĐ";
    public bool CoGoiHieuLuc { get; set; }
    public string? MaGoiHienTai { get; set; }
    public string? TenGoiHienTai { get; set; }
    public DateTime? NgayHetHanHienTai { get; set; }
    public List<UpgradePackageItemVM> DanhSachGoi { get; set; } = new();
}

public class UpgradePackageItemVM
{
    public string MaGoi { get; set; } = string.Empty;
    public string TenGoi { get; set; } = string.Empty;
    public string TieuDePhu { get; set; } = string.Empty;
    public string MoTaNgan { get; set; } = string.Empty;
    public decimal GiaTien { get; set; }
    public string GiaTienFormatted { get; set; } = string.Empty;
    public int HieuLucThang { get; set; }
    public string HieuLucFormatted { get; set; } = string.Empty;
    public string MauHeaderCss { get; set; } = "pricing-bg-blue";
    public bool LaGoiDangDung { get; set; }
    public bool DuSoDuVi { get; set; }
    public List<string> DacQuyen { get; set; } = new();
}
