namespace DayHocTrucTuyen.Models.Entities;

public partial class BaiDang
{
    public string MaBai { get; set; } = null!;

    public string MaLop { get; set; } = null!;

    public string MaNd { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string NoiDung { get; set; } = null!;

    public string? DinhKem { get; set; }

    public bool TrangThai { get; set; } = true;

    public virtual LopHoc MaLopNavigation { get; set; } = null!;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual Ghim? Ghim { get; set; }

    public virtual ICollection<BinhLuan> BinhLuans { get; set; } = new List<BinhLuan>();

    public virtual ICollection<CamXuc> CamXucs { get; set; } = new List<CamXuc>();
}
