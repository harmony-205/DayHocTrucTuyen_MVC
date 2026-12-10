using System.ComponentModel.DataAnnotations;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;

namespace DayHocTrucTuyen.ViewModels.User;

public class UserManageIndexVM
{
    public NguoiDung NguoiDung { get; set; } = null!;
    public ProfileHeaderVM Header { get; set; } = null!;
    public ProfileStatsWidgetVM Stats { get; set; } = null!;
    public decimal SoDuVi { get; set; }
    public string SoDuViFormatted { get; set; } = "0 VNĐ";
    public int NamHienTai { get; set; } = DateTime.Now.Year;
    public List<int> DanhSachNam { get; set; } = new();
    public List<YeuCauThanhToan> YeuCauRutTienGanDay { get; set; } = new();
}

public class WithdrawRequestVM
{
    [Required(ErrorMessage = "Vui lòng chọn phương thức nhận tiền.")]
    [StringLength(50, ErrorMessage = "Phương thức thanh toán tối đa 50 ký tự.")]
    public string LoaiThanhToan { get; set; } = "MoMo";

    [Required(ErrorMessage = "Vui lòng nhập số tài khoản / số điện thoại MoMo.")]
    [StringLength(50, MinimumLength = 8, ErrorMessage = "Số tài khoản phải từ 8 đến 50 ký tự.")]
    [RegularExpression(@"^[0-9A-Za-z\-\s]{8,50}$", ErrorMessage = "Số tài khoản không đúng định dạng.")]
    public string SoTaiKhoan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số tiền cần rút.")]
    [Range(10_000, 50_000_000, ErrorMessage = "Số tiền rút phải từ 10.000 VNĐ đến 50.000.000 VNĐ.")]
    public decimal SoTien { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class NotificationDetailVM
{
    public int TongSoThongBao { get; set; }
    public int SoChuaDoc { get; set; }
    public List<NotificationItemVM> DanhSach { get; set; } = new();
}

public class NotificationItemVM
{
    public string MaTb { get; set; } = string.Empty;
    public string LoaiTb { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public DateTime ThoiGian { get; set; }
    public string ThoiGianTuongDoi { get; set; } = string.Empty;
    public bool DaXem { get; set; }
    public string LienKet { get; set; } = "/user/notification/Detail";
    public string IconClass { get; set; } = "bi-bell-fill";
    public string BadgeColorClass { get; set; } = "bg-primary-subtle text-primary";
}

public class ChatIndexVM
{
    public string CurrentUserId { get; set; } = string.Empty;
    public string CurrentUserName { get; set; } = string.Empty;
    public string CurrentUserAvatar { get; set; } = "/images/default-avatar.svg";
    public string? SelectedPeerMaNd { get; set; }
    public List<ChatConversationItemVM> HoiThoai { get; set; } = new();
    public List<ChatContactItemVM> DanhBa { get; set; } = new();
}

public class ChatConversationItemVM
{
    public string PeerMaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string TenVaiTro { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameCss { get; set; } = string.Empty;
    public bool IsOnline { get; set; }
    public string? TinNhanCuoi { get; set; }
    public DateTime? ThoiGianCuoi { get; set; }
    public int SoChuaXem { get; set; }
}

public class ChatContactItemVM
{
    public string MaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string TenVaiTro { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public bool IsOnline { get; set; }
}
