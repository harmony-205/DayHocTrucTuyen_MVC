namespace DayHocTrucTuyen.Models.Entities;

public partial class XemTrang
{
    public string MaXt { get; set; } = null!;

    public string NguoiXem { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string NguoiDung { get; set; } = null!;

    public virtual NguoiDung NguoiXemNavigation { get; set; } = null!;
}
