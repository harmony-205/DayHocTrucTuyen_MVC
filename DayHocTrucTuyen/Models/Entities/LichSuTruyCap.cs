namespace DayHocTrucTuyen.Models.Entities;

public partial class LichSuTruyCap
{
    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string MaNd { get; set; } = null!;

    public string MaLop { get; set; } = null!;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual LopHoc MaLopNavigation { get; set; } = null!;
}
