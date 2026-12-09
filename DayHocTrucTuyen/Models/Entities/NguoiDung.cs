namespace DayHocTrucTuyen.Models.Entities;

public partial class NguoiDung
{
    public string MaNd { get; set; } = null!;

    public string MaLoai { get; set; } = null!;

    public string? HoLot { get; set; }

    public string Ten { get; set; } = null!;

    public DateTime? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

    public string? Sdt { get; set; }

    public string Email { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string? ImgAvt { get; set; }

    public string? ImgBg { get; set; }

    public bool TrangThai { get; set; } = true;

    public string? MoTa { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public string? BiDanh { get; set; }

    public virtual LoaiNd MaLoaiNavigation { get; set; } = null!;

    public virtual PheDuyet? PheDuyet { get; set; }

    public virtual TrangThaiNangCap? TrangThaiNangCap { get; set; }

    public virtual ViNguoiDung? ViNguoiDung { get; set; }

    public virtual ICollection<LopHoc> LopHocs { get; set; } = new List<LopHoc>();

    public virtual ICollection<HocSinhThuocLop> HocSinhThuocLops { get; set; } = new List<HocSinhThuocLop>();

    public virtual ICollection<DanhGiaLop> DanhGiaLops { get; set; } = new List<DanhGiaLop>();

    public virtual ICollection<LichSuTruyCap> LichSuTruyCaps { get; set; } = new List<LichSuTruyCap>();

    public virtual ICollection<BaiDang> BaiDangs { get; set; } = new List<BaiDang>();

    public virtual ICollection<BinhLuan> BinhLuans { get; set; } = new List<BinhLuan>();

    public virtual ICollection<CamXuc> CamXucs { get; set; } = new List<CamXuc>();

    public virtual ICollection<ThoiGianLamBai> ThoiGianLamBais { get; set; } = new List<ThoiGianLamBai>();

    public virtual ICollection<CauTraLoi> CauTraLois { get; set; } = new List<CauTraLoi>();

    public virtual ICollection<BiCamThi> BiCamThis { get; set; } = new List<BiCamThi>();

    public virtual ICollection<LichSuGiaoDich> LichSuGiaoDichs { get; set; } = new List<LichSuGiaoDich>();

    public virtual ICollection<YeuCauThanhToan> YeuCauThanhToans { get; set; } = new List<YeuCauThanhToan>();

    public virtual ICollection<TinNhan> TinNhanNguoiGuis { get; set; } = new List<TinNhan>();

    public virtual ICollection<TinNhan> TinNhanNguoiNhans { get; set; } = new List<TinNhan>();

    public virtual ICollection<ThichTrang> ThichTrangNguoiDungs { get; set; } = new List<ThichTrang>();

    public virtual ICollection<ThichTrang> ThichTrangNguoiThichs { get; set; } = new List<ThichTrang>();

    public virtual ICollection<XemTrang> XemTrangs { get; set; } = new List<XemTrang>();

    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();

    public virtual ICollection<BaoCao> BaoCaos { get; set; } = new List<BaoCao>();
}
