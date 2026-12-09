namespace DayHocTrucTuyen.Models.Entities;

public partial class TrangThaiNangCap
{
    public string MaNd { get; set; } = null!;

    public string MaGoi { get; set; } = null!;

    public DateTime NgayDangKy { get; set; } = DateTime.Now;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual GoiNangCap MaGoiNavigation { get; set; } = null!;
}
