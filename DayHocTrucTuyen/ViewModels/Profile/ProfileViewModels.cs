using System.ComponentModel.DataAnnotations;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;

namespace DayHocTrucTuyen.ViewModels.Profile;

public class ProfileInfoVM
{
    public NguoiDung NguoiDung { get; set; } = null!;
    public string TenVaiTro { get; set; } = "Học sinh";
    public bool IsOwnProfile { get; set; }
    public bool DaYeuThich { get; set; }

    public ProfileHeaderVM Header { get; set; } = null!;
    public ProfileStatsWidgetVM Stats { get; set; } = null!;

    public bool CoGoiNangCapHieuLuc { get; set; }
    public string? TenGoiNangCap { get; set; }
    public DateTime? NgayHetHanGoi { get; set; }

    /// <summary>
    /// Thông tin xét duyệt lên Giáo viên (chỉ hiển thị cho chính chủ là Học sinh).
    /// </summary>
    public PheDuyet? PheDuyetGiaoVien { get; set; }
}

public class ProfileEditVM
{
    public string? MaNd { get; set; }

    [StringLength(50, ErrorMessage = "Họ lót tối đa 50 ký tự.")]
    public string? HoLot { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập Tên.")]
    [StringLength(30, ErrorMessage = "Tên tối đa 30 ký tự.")]
    public string Ten { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn Ngày sinh.")]
    [DataType(DataType.Date)]
    public DateTime? NgaySinh { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn Giới tính.")]
    [StringLength(15, ErrorMessage = "Giới tính tối đa 15 ký tự.")]
    public string GioiTinh { get; set; } = "Nam";

    [Required(ErrorMessage = "Vui lòng nhập Số điện thoại.")]
    [StringLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    [RegularExpression(@"^[0-9+\-\s]{8,15}$", ErrorMessage = "Số điện thoại không đúng định dạng (8-15 chữ số).")]
    public string Sdt { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Bí danh tối đa 50 ký tự.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]*$", ErrorMessage = "Bí danh chỉ được chứa chữ cái không dấu, chữ số và ký tự '-', '_', '.'.")]
    public string? BiDanh { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    // Dữ liệu hiển thị tĩnh bên cột trái (Màn 13) — không dùng để cập nhật quyền hay trạng thái
    public string HoTenHienTai { get; set; } = string.Empty;
    public string TenVaiTro { get; set; } = "Học sinh";
    public string MoTaVaiTro { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameCss { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
