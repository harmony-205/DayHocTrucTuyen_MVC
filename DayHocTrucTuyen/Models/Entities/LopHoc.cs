namespace DayHocTrucTuyen.Models.Entities;

public partial class LopHoc
{
    public string MaLop { get; set; } = null!;

    public string MaNd { get; set; } = null!;

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public string TenLop { get; set; } = null!;

    public string BiDanh { get; set; } = null!;

    public decimal GiaTien { get; set; }

    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;

    public string? ImgBia { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual ICollection<LopThuocTag> LopThuocTags { get; set; } = new List<LopThuocTag>();

    public virtual ICollection<HocSinhThuocLop> HocSinhThuocLops { get; set; } = new List<HocSinhThuocLop>();

    public virtual ICollection<DanhGiaLop> DanhGiaLops { get; set; } = new List<DanhGiaLop>();

    public virtual ICollection<LichSuTruyCap> LichSuTruyCaps { get; set; } = new List<LichSuTruyCap>();

    public virtual ICollection<BaiDang> BaiDangs { get; set; } = new List<BaiDang>();

    public virtual ICollection<PhongThi> PhongThis { get; set; } = new List<PhongThi>();
}
