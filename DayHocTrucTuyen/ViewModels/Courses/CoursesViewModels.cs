using System.ComponentModel.DataAnnotations;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.AspNetCore.Http;

namespace DayHocTrucTuyen.ViewModels.Courses;

/// <summary>
/// Thẻ ngang hiển thị một lớp học trên trang Classroom (Màn 15).
/// Dùng chung cho cả khu vực "Lớp của bạn" và "Lớp bạn đã tham gia".
/// </summary>
public class ClassroomCourseItemVM
{
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string BiDanh { get; set; } = string.Empty;
    public string MoTa { get; set; } = "Lớp chưa có thông tin mô tả !";
    public string ImgBia { get; set; } = "/images/default-course.svg";
    public string GiaTienFormatted { get; set; } = "Miễn phí";
    public bool LaMienPhi { get; set; }
    public bool TrangThai { get; set; } = true;

    public string MaGiaoVien { get; set; } = string.Empty;
    public string TenGiaoVien { get; set; } = string.Empty;
    public string AvatarGiaoVien { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameGiaoVien { get; set; } = string.Empty;

    public bool LaChuLop { get; set; }
    public string VaiTroNhan { get; set; } = "là thành viên";
    public DateTime NgayHienThi { get; set; }

    public int SoThanhVien { get; set; }
    public int SoBaiDang { get; set; }
    public int SoCamXuc { get; set; }
    public List<string> Tags { get; set; } = new();
}

/// <summary>
/// ViewModel cho Màn 15: Danh sách lớp học (Classroom).
/// </summary>
public class ClassroomIndexVM
{
    public string? TuKhoa { get; set; }
    public bool CoQuyenTaoLop { get; set; }
    public int GioiHanUploadMb { get; set; } = 10;

    public List<ClassroomCourseItemVM> LopCuaBan { get; set; } = new();
    public int TongLopCuaBan { get; set; }

    public List<ClassroomCourseItemVM> LopDaThamGia { get; set; } = new();
    public int TongLopDaThamGia { get; set; }

    public List<Tag> DanhSachTag { get; set; } = new();
    public ClassroomOverviewSidebarVM OverviewSidebar { get; set; } = new();
}

/// <summary>
/// Thẻ gợi ý khóa học trong Carousel "Dành cho bạn" ở cuối Màn 16 &amp; Màn 17.
/// </summary>
public class SuggestedCourseItemVM
{
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string BiDanh { get; set; } = string.Empty;
    public string ImgBia { get; set; } = "/images/default-course.svg";
    public string GiaTienFormatted { get; set; } = "Miễn phí";
    public bool LaMienPhi { get; set; }
    public string TenGiaoVienNgan { get; set; } = string.Empty;
    public string AvatarGiaoVien { get; set; } = "/images/default-avatar.svg";
    public List<string> Tags { get; set; } = new();
}

/// <summary>
/// ViewModel cho một bình luận dưới bài đăng trong lớp học (Màn 17).
/// </summary>
public class PostCommentItemVM
{
    public string MaBai { get; set; } = string.Empty;
    public string MaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameCss { get; set; } = string.Empty;
    public DateTime ThoiGian { get; set; }
    public long ThoiGianTicks => ThoiGian.Ticks;
    public string NoiDung { get; set; } = string.Empty;
    public string? DinhKemUrl { get; set; }
    public string? DinhKemTenHienThi { get; set; }
    public bool CoQuyenXoa { get; set; }
}

/// <summary>
/// ViewModel cho một thẻ bài đăng trên bảng tin lớp học (Màn 17).
/// </summary>
public class PostCardVM
{
    public string MaBai { get; set; } = string.Empty;
    public string MaLop { get; set; } = string.Empty;
    public string MaTacGia { get; set; } = string.Empty;
    public string HoTenTacGia { get; set; } = string.Empty;
    public string VaiTroTacGia { get; set; } = string.Empty;
    public string AvatarTacGia { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameTacGia { get; set; } = string.Empty;
    public DateTime ThoiGian { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public string? DinhKemUrl { get; set; }
    public string? DinhKemTenHienThi { get; set; }

    public bool TrangThaiMoTuongTac { get; set; } = true;
    public bool DaGhim { get; set; }
    public bool DaThich { get; set; }
    public int SoLuotThich { get; set; }

    public bool LaChuLop { get; set; }
    public bool CoQuyenQuanLyBai { get; set; }

    public List<PostCommentItemVM> BinhLuans { get; set; } = new();
}

/// <summary>
/// ViewModel cho Màn 16 (Khóa học chưa tham gia - DetailGuest) và Màn 17 (Khóa học đã tham gia - Detail).
/// </summary>
public class RoomDetailVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public NguoiDung NguoiDungHienTai { get; set; } = null!;

    public bool LaChuLop { get; set; }
    public bool LaAdmin { get; set; }
    public bool LaHocVien { get; set; }
    public bool CoQuyenXemNoiDung => LaChuLop || LaAdmin || LaHocVien;

    public decimal SoDuViHienTai { get; set; }
    public string SoDuViFormatted { get; set; } = "0 VNĐ";
    public int GioiHanUploadMb { get; set; } = 10;

    public double DiemDanhGiaTrungBinh { get; set; }
    public int TongSoDanhGia { get; set; }
    public int? DiemDanhGiaCuaToi { get; set; }
    public string? NhanXetDanhGiaCuaToi { get; set; }

    public List<string> Tags { get; set; } = new();
    public List<PostCardVM> DanhSachBaiDang { get; set; } = new();
    public ClassroomSidebarVM Sidebar { get; set; } = null!;
    public List<SuggestedCourseItemVM> KhoaHocGoiY { get; set; } = new();
}

/// <summary>
/// ViewModel &amp; Form Input cho Màn 18: Đổi thông tin lớp học (GV chủ lớp).
/// </summary>
public class EditRoomVM
{
    [Required(ErrorMessage = "Thiếu mã lớp học.")]
    public string MaLop { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên lớp học.")]
    [StringLength(150, ErrorMessage = "Tên lớp tối đa 150 ký tự.")]
    public string TenLop { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập bí danh lớp học.")]
    [StringLength(50, ErrorMessage = "Bí danh tối đa 50 ký tự.")]
    [RegularExpression(@"^[a-zA-Z0-9\-_]+$", ErrorMessage = "Bí danh chỉ gồm chữ cái không dấu, chữ số, dấu gạch ngang hoặc gạch dưới.")]
    public string BiDanh { get; set; } = string.Empty;

    [Range(0, 100_000_000, ErrorMessage = "Giá tiền phải từ 0 đến 100.000.000 VNĐ.")]
    public decimal GiaTien { get; set; }

    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    public string? MoTa { get; set; }

    public IFormFile? ImgBiaFile { get; set; }

    public List<string> SelectedTagIds { get; set; } = new();

    // Dữ liệu hiển thị 3 cột cho Màn 18
    public LopHoc? LopHoc { get; set; }
    public List<Tag> DanhSachTag { get; set; } = new();
    public ClassroomSidebarVM? Sidebar { get; set; }
}

/// <summary>
/// Dữ liệu gửi lên khi tạo lớp học mới từ Modal trên Màn 15 (POST /courses/room/createRoom).
/// </summary>
public class CreateRoomInputVM
{
    [Required(ErrorMessage = "Vui lòng nhập tên lớp học.")]
    [StringLength(150, ErrorMessage = "Tên lớp tối đa 150 ký tự.")]
    public string TenLop { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Bí danh tối đa 50 ký tự.")]
    public string? BiDanh { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Giá tiền phải từ 0 đến 100.000.000 VNĐ.")]
    public decimal GiaTien { get; set; }

    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    public string? MoTa { get; set; }

    public IFormFile? ImgBiaFile { get; set; }

    public List<string> TagIds { get; set; } = new();
}

public class RatingRoomInputVM
{
    [Required]
    public string MaLop { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5 sao.")]
    public int MucDo { get; set; } = 5;

    [StringLength(500, ErrorMessage = "Nhận xét tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class CreatePostInputVM
{
    [Required]
    public string MaLop { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Nội dung bài đăng tối đa 4000 ký tự.")]
    public string? NoiDung { get; set; }

    public IFormFile? DinhKemFile { get; set; }
}

public class CreateCommentInputVM
{
    [Required]
    public string MaBai { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Nội dung bình luận tối đa 2000 ký tự.")]
    public string? NoiDung { get; set; }

    public IFormFile? DinhKemFile { get; set; }
}

public class CreateReportInputVM
{
    [Required(ErrorMessage = "Thiếu chỉ mục đối tượng báo cáo.")]
    [StringLength(300)]
    public string ChiMuc { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung báo cáo vi phạm.")]
    [StringLength(1000, ErrorMessage = "Nội dung báo cáo tối đa 1000 ký tự.")]
    public string NoiDung { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}
