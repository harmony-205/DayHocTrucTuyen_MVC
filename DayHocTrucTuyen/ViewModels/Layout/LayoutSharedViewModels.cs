using DayHocTrucTuyen.Models.Entities;

namespace DayHocTrucTuyen.ViewModels.Layout;

public class AuthIntroStatsVM
{
    public int TongThanhVien { get; set; }
    public int TongLopHoc { get; set; }
}

public class AppHeaderVM
{
    public bool IsAuthenticated { get; set; }
    public string MaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = "Khách";
    public string Ten { get; set; } = "Khách";
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public string AvatarFrameCss { get; set; } = string.Empty;
    public bool LaAdmin { get; set; }
    public bool LaGiaoVien { get; set; }
    public int SoLopHoatDong { get; set; }
    public int SoThongBaoChuaDoc { get; set; }
    public int SoTinNhanChuaDoc { get; set; }
    public List<ThongBao> ThongBaoGanDay { get; set; } = new();
}

public class BannerHeaderVM
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string? IconClass { get; set; }
}

public class ProfileHeaderVM
{
    public NguoiDung NguoiDung { get; set; } = null!;
    public string TenVaiTro { get; set; } = "Học sinh";
    public string SoDuViFormatted { get; set; } = "0 VNĐ";
    public bool ShowWalletControls { get; set; }
    public bool ShowEditMediaControls { get; set; }
    public bool IsOwnProfile { get; set; }
    public bool DaYeuThich { get; set; }
}

public class ProfileStatsWidgetVM
{
    public string MaNd { get; set; } = string.Empty;
    public int TongLuotThich { get; set; }
    public int LuotThichTuanNay { get; set; }
    public int TongLuotGheTham { get; set; }
    public int LuotGheThamTuanNay { get; set; }
}

public class ClassroomSidebarVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public bool LaChuLop { get; set; }
    public bool LaChuLopHoacAdmin { get; set; }
    public bool LaThanhVien { get; set; }
    public List<BaiDang> DanhSachBaiGhim { get; set; } = new();
    public List<NguoiDung> DanhSachThanhVien { get; set; } = new();
}

public class ClassroomOverviewSidebarVM
{
    public int TongLopThamGia { get; set; }
    public int TongBaiDang { get; set; }
    public int TongBinhLuan { get; set; }
    public int TongCamXuc { get; set; }
    public List<ThongBao> HoatDongGanDay { get; set; } = new();
}
