namespace DayHocTrucTuyen.Models.Entities;

public partial class CamXuc
{
    public string MaNd { get; set; } = null!;

    public string MaBai { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual BaiDang MaBaiNavigation { get; set; } = null!;
}
