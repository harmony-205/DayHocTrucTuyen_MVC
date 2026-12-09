namespace DayHocTrucTuyen.Models.Entities;

public partial class DanhGiaLop
{
    public string MaDg { get; set; } = null!;

    public string MaNd { get; set; } = null!;

    public string MaLop { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public int MucDo { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual LopHoc MaLopNavigation { get; set; } = null!;
}
