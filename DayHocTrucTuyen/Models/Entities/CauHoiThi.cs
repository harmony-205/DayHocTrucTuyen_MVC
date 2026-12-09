namespace DayHocTrucTuyen.Models.Entities;

public partial class CauHoiThi
{
    public int Stt { get; set; }

    public string MaPhong { get; set; } = null!;

    public string CauHoi { get; set; } = null!;

    public string? LoiGiai { get; set; }

    public string DapAn { get; set; } = null!;

    public virtual PhongThi MaPhongNavigation { get; set; } = null!;

    public virtual ICollection<CauTraLoi> CauTraLois { get; set; } = new List<CauTraLoi>();
}
