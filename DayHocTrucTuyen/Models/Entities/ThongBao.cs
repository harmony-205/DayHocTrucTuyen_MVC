namespace DayHocTrucTuyen.Models.Entities;

public partial class ThongBao
{
    public string MaTb { get; set; } = null!;

    public string MaNd { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string LoaiTb { get; set; } = null!;

    public string TieuDe { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    /// <summary>
    /// false: Chưa đọc, true: Đã đọc
    /// </summary>
    public bool TrangThai { get; set; }

    public string? LienKet { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
