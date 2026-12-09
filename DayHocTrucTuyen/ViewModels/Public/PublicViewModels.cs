using System.ComponentModel.DataAnnotations;
using DayHocTrucTuyen.Models.Entities;

namespace DayHocTrucTuyen.ViewModels.Public;

public class PublicStatsVM
{
    public int TongKhoaHoc { get; set; }
    public int TongThanhVien { get; set; }
    public int TongGiaoVien { get; set; }
    public int TongHocSinh { get; set; }
}

public class PublicCourseCardVM
{
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string BiDanh { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public decimal GiaTien { get; set; }
    public string GiaTienFormatted { get; set; } = "Miễn phí";
    public bool LaMienPhi { get; set; }
    public string ImgBia { get; set; } = "/images/default-course.svg";
    public string MaGiaoVien { get; set; } = string.Empty;
    public string TenGiaoVien { get; set; } = string.Empty;
    public string AvatarGiaoVien { get; set; } = "/images/default-avatar.svg";
    public int SoThanhVien { get; set; }
    public int SoLuotTruyCap { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class HomePageVM
{
    public PublicStatsVM Stats { get; set; } = new();
    public List<Tag> DanhSachTag { get; set; } = new();
    public List<PublicCourseCardVM> KhoaHocPhoBien { get; set; } = new();
}

public class CoursesPageVM
{
    public string? TuKhoa { get; set; }
    public string? MaTag { get; set; }
    public string? TenTagDangLoc { get; set; }
    public List<Tag> DanhSachTag { get; set; } = new();
    public List<PublicCourseCardVM> KhoaHoc { get; set; } = new();
    public int TongSoKhoaHoc { get; set; }
    public int PageSize { get; set; } = 9;
    public bool HasMore { get; set; }
    public bool DaDangNhap { get; set; }
}

public class EventsPageVM
{
    public bool DaDangNhap { get; set; }
    public bool DaNhanQuaChaoMung { get; set; }
    public string? SoTienDaNhanFormatted { get; set; }
}

public class ContactFormVM
{
    [Required(ErrorMessage = "Vui lòng nhập tên của bạn.")]
    [StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email của bạn.")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề.")]
    [StringLength(150)]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung muốn gửi.")]
    [StringLength(2000)]
    public string NoiDung { get; set; } = string.Empty;
}
