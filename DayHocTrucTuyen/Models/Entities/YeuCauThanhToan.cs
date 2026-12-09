namespace DayHocTrucTuyen.Models.Entities;

public partial class YeuCauThanhToan
{
    public string MaNd { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string LoaiThanhToan { get; set; } = null!;

    public string SoTaiKhoan { get; set; } = null!;

    public decimal SoTien { get; set; }

    /// <summary>
    /// 0: Đang chờ xử lý, 1: Đã chuyển tiền, 2: Từ chối & hoàn tiền
    /// </summary>
    public int TrangThai { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
