namespace DayHocTrucTuyen.Models.Entities;

public partial class LichSuGiaoDich
{
    public string MaNd { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    /// <summary>
    /// true: Thu tiền vào (+), false: Chi tiền ra (-)
    /// </summary>
    public bool ThuVao { get; set; }

    public decimal SoTien { get; set; }

    public decimal SoDu { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
