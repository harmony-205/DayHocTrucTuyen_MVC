namespace DayHocTrucTuyen.Models.Entities;

public partial class PheDuyet
{
    public string MaNd { get; set; } = null!;

    public DateTime NgayDangKy { get; set; } = DateTime.Now;

    /// <summary>
    /// 0: Đang chờ duyệt, 1: Đã chấp thuận, 2: Đã từ chối
    /// </summary>
    public int TrangThai { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
