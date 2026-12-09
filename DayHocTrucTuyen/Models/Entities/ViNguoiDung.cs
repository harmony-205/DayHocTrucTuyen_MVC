namespace DayHocTrucTuyen.Models.Entities;

public partial class ViNguoiDung
{
    public string MaNd { get; set; } = null!;

    public decimal SoDu { get; set; }

    public DateTime NgayMo { get; set; } = DateTime.Now;

    public bool TrangThai { get; set; } = true;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
