namespace DayHocTrucTuyen.Models.Entities;

public partial class BaoCao
{
    public string MaBaoCao { get; set; } = null!;

    public string MaNd { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string ChiMuc { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public string? GhiChu { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
