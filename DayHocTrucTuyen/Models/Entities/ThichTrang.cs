namespace DayHocTrucTuyen.Models.Entities;

public partial class ThichTrang
{
    public string MaYt { get; set; } = null!;

    public string NguoiDung { get; set; } = null!;

    public string NguoiThich { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public virtual NguoiDung NguoiDungNavigation { get; set; } = null!;

    public virtual NguoiDung NguoiThichNavigation { get; set; } = null!;
}
