using System.ComponentModel.DataAnnotations;

namespace DayHocTrucTuyen.ViewModels.Admin;

public class AdminUserListPageVM
{
    public int TongNguoiDung { get; set; }
    public int DangHoatDong { get; set; }
    public int BiKhoa { get; set; }
    public int ChoDuyetGiaoVien { get; set; }
}

public class AdminApprovePageVM
{
    public int DangChoDuyet { get; set; }
    public int DaChapThuan { get; set; }
    public int DaTuChoi { get; set; }
}

public class AdminGiveMoneyPageVM
{
    public int DangChoXuLy { get; set; }
    public int DaChuyenTien { get; set; }
    public int DaTuChoiHoanTien { get; set; }
    public decimal TongTienChoDuyet { get; set; }
    public string TongTienChoDuyetFormatted { get; set; } = "0 VNĐ";
}

public class AdminRoomListPageVM
{
    public int TongLopHoc { get; set; }
    public int DangHoatDong { get; set; }
    public int BiKhoa { get; set; }
    public int TongHocVienGhiDanh { get; set; }
}

public class AdminReportPageVM
{
    public int TongBaoCao { get; set; }
    public int BaoCaoTuanNay { get; set; }
}

public class LockUserRequestVM
{
    [Required(ErrorMessage = "Thiếu mã người dùng.")]
    public string MaNd { get; set; } = string.Empty;

    /// <summary>
    /// Nếu null sẽ đảo trạng thái hiện tại; true = mở khóa, false = khóa tài khoản.
    /// </summary>
    public bool? TrangThai { get; set; }

    [StringLength(300)]
    public string? LyDo { get; set; }
}

public class ApproveTeacherRequestVM
{
    [Required(ErrorMessage = "Thiếu mã người dùng.")]
    public string MaNd { get; set; } = string.Empty;

    public bool Approve { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class GiveMoneyActionVM
{
    [Required(ErrorMessage = "Thiếu mã người dùng.")]
    public string MaNd { get; set; } = string.Empty;

    [Required(ErrorMessage = "Thiếu thời điểm yêu cầu rút tiền.")]
    public string ThoiGian { get; set; } = string.Empty;

    public bool Approve { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class LockRoomRequestVM
{
    [Required(ErrorMessage = "Thiếu mã lớp học.")]
    public string MaLop { get; set; } = string.Empty;

    /// <summary>
    /// Nếu null sẽ đảo trạng thái hiện tại; true = mở lớp, false = khóa lớp.
    /// </summary>
    public bool? TrangThai { get; set; }

    [StringLength(300)]
    public string? LyDo { get; set; }
}

public class AdminSendNotiVM
{
    [Required(ErrorMessage = "Thiếu mã người nhận thông báo.")]
    public string MaNd { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề thông báo.")]
    [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung thông báo.")]
    [StringLength(1000, ErrorMessage = "Nội dung tối đa 1.000 ký tự.")]
    public string NoiDung { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Liên kết tối đa 300 ký tự.")]
    public string? LienKet { get; set; }
}

public class RemoveReportRequestVM
{
    [Required(ErrorMessage = "Thiếu mã báo cáo.")]
    public string MaBaoCao { get; set; } = string.Empty;
}
