namespace DayHocTrucTuyen.Models.Entities;

public partial class PhongThi
{
    public string MaPhong { get; set; } = null!;

    public string MaLop { get; set; } = null!;

    public string TenPhong { get; set; } = null!;

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public string? MatKhau { get; set; }

    public DateTime NgayMo { get; set; }

    public DateTime NgayDong { get; set; }

    public int LuotThi { get; set; } = 1;

    public bool XemLai { get; set; } = true;

    /// <summary>
    /// Thời lượng làm bài (phút)
    /// </summary>
    public int ThoiLuong { get; set; } = 45;

    public virtual LopHoc MaLopNavigation { get; set; } = null!;

    public virtual ICollection<CauHoiThi> CauHoiThis { get; set; } = new List<CauHoiThi>();

    public virtual ICollection<ThoiGianLamBai> ThoiGianLamBais { get; set; } = new List<ThoiGianLamBai>();

    public virtual ICollection<BiCamThi> BiCamThis { get; set; } = new List<BiCamThi>();
}
