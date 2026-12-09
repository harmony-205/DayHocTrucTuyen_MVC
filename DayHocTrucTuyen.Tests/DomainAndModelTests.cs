using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Tests;

public class NguoiDungTests
{
    [Fact]
    public void MaHoaMatKhauMd5_TraVeChuoiHexThuongChuan()
    {
        Assert.Equal("e10adc3949ba59abbe56e057f20f883e", NguoiDung.MaHoaMatKhauMd5("123456"));
    }

    [Fact]
    public void KiemTraMatKhau_DungVaSai()
    {
        var u = new NguoiDung { Ten = "A", Email = "a@a.com" };
        u.DatMatKhauMoi("secret");
        Assert.True(u.KiemTraMatKhau("secret"));
        Assert.False(u.KiemTraMatKhau("Secret"));
    }

    [Theory]
    [InlineData("PRE", 12, -3, true, "frame-pre", 100)]
    [InlineData("VIP", 1, -2, false, "", 10)]
    [InlineData("SVIP", 6, -2, true, "frame-svip", 50)]
    public void GoiNangCap_HieuLucKhungVaGioiHanUpload(string maGoi, int hieuLuc, int thangTruoc, bool conHan, string khung, int mb)
    {
        var u = new NguoiDung
        {
            MaNd = "U1", Ten = "A", Email = "a@a.com",
            TrangThaiNangCap = new TrangThaiNangCap
            {
                MaNd = "U1", MaGoi = maGoi,
                NgayDangKy = DateTime.Now.AddMonths(thangTruoc),
                MaGoiNavigation = new GoiNangCap { MaGoi = maGoi, TenGoi = maGoi, HieuLuc = hieuLuc }
            }
        };

        Assert.Equal(conHan, u.DangCoGoiNangCapHieuLuc());
        Assert.Equal(khung, u.LayKhungAvatarCssClass());
        Assert.Equal(conHan ? mb : 10, u.LayGioiHanUploadMb());
    }
}

public class LopHocTests
{
    [Fact]
    public void LopMienPhi_KhongCoDoanhThu()
    {
        var l = new LopHoc { GiaTien = 0 };
        Assert.Equal("Miễn phí", l.DinhDangGiaTien());
        Assert.Equal(0m, l.TinhDoanhThuGiaoVien());
    }

    [Fact]
    public void LopCoPhi_ChiaDoanhThu90_10()
    {
        var l = new LopHoc { GiaTien = 60_000m };
        Assert.Equal(54_000m, l.TinhDoanhThuGiaoVien());
        Assert.Equal(6_000m, l.TinhPhiNenTang());
    }

    [Fact]
    public void SinhBiDanh_DungDinhDangXxxXxxXxx()
    {
        Assert.Matches("^[a-z]{3}-[a-z]{3}-[a-z]{3}$", LopHoc.SinhBiDanhNgauNhien());
    }
}

public class ThiCuTests
{
    [Fact]
    public void ChuanHoaDapAn_SapXepVaVietHoa()
    {
        Assert.Equal("A,C", CauHoiThi.ChuanHoaDapAn(" c, a "));
        Assert.Equal(string.Empty, CauHoiThi.ChuanHoaDapAn(null));
    }

    private static PhongThi TaoPhong() => new()
    {
        MaPhong = "P1", MaLop = "L1", TenPhong = "Thi", LuotThi = 3,
        CauHoiThis =
        {
            new CauHoiThi { Stt = 1, MaPhong = "P1", CauHoi = "q1", DapAn = "A" },
            new CauHoiThi { Stt = 2, MaPhong = "P1", CauHoi = "q2", DapAn = "B" },
            new CauHoiThi { Stt = 3, MaPhong = "P1", CauHoi = "q3", DapAn = "C" },
            new CauHoiThi { Stt = 4, MaPhong = "P1", CauHoi = "q4", DapAn = "D" }
        }
    };

    [Fact]
    public void TinhDiemVaDiemCaoNhat_TheoTungLuotThi()
    {
        var p = TaoPhong();
        p.ThoiGianLamBais.Add(new ThoiGianLamBai { MaNd = "U1", MaPhong = "P1", LanThu = 1 });
        p.ThoiGianLamBais.Add(new ThoiGianLamBai { MaNd = "U1", MaPhong = "P1", LanThu = 2 });

        var traLoi = new List<CauTraLoi>
        {
            // Lượt 1: đúng 1/4
            new() { Stt = 1, MaPhong = "P1", MaNd = "U1", LanThu = 1, DapAn = "a" },
            new() { Stt = 2, MaPhong = "P1", MaNd = "U1", LanThu = 1, DapAn = "C" },
            // Lượt 2: đúng 3/4
            new() { Stt = 1, MaPhong = "P1", MaNd = "U1", LanThu = 2, DapAn = "A" },
            new() { Stt = 2, MaPhong = "P1", MaNd = "U1", LanThu = 2, DapAn = "B" },
            new() { Stt = 3, MaPhong = "P1", MaNd = "U1", LanThu = 2, DapAn = "C" }
        };

        Assert.Equal(2.5, p.TinhDiemLanThi("U1", 1, traLoi));
        Assert.Equal(7.5, p.TinhDiemLanThi("U1", 2, traLoi));
        Assert.Equal(7.5, p.TinhDiemCaoNhat("U1", traLoi));
        Assert.Equal(1, p.SoLuotConLai("U1"));
    }

    [Fact]
    public void DangTrongThoiGianMo_KiemTraKhoang()
    {
        var p = new PhongThi { NgayMo = DateTime.Now.AddHours(-1), NgayDong = DateTime.Now.AddHours(1) };
        Assert.True(p.DangTrongThoiGianMo());
        Assert.False(p.DangTrongThoiGianMo(DateTime.Now.AddDays(1)));
    }
}

public class ViNguoiDungTests
{
    [Fact]
    public void CongTru_CapNhatSoDuVaTaoLichSu()
    {
        var vi = new ViNguoiDung { MaNd = "U1", SoDu = 100_000m };
        var ls1 = vi.TruTien(60_000m, "Phí tham gia lớp");
        Assert.Equal(40_000m, vi.SoDu);
        Assert.False(ls1.ThuVao);
        Assert.Equal(40_000m, ls1.SoDu);

        var ls2 = vi.CongTien(10_000m, "Nạp tiền");
        Assert.True(ls2.ThuVao);
        Assert.Equal(50_000m, vi.SoDu);
    }

    [Fact]
    public void TruTien_KhongDuSoDu_NémNgoaiLe()
    {
        var vi = new ViNguoiDung { MaNd = "U1", SoDu = 1_000m };
        Assert.Throws<InvalidOperationException>(() => vi.TruTien(5_000m, "x"));
    }
}

public class ContextModelTests
{
    private static DayHocTrucTuyenContext TaoContext() =>
        new(new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public void Model_Co30Bang_28ErdVa2Rbac()
    {
        using var ctx = TaoContext();
        Assert.Equal(30, ctx.Model.GetEntityTypes().Count());
    }

    [Theory]
    [InlineData(typeof(HocSinhThuocLop), 2)]
    [InlineData(typeof(CamXuc), 2)]
    [InlineData(typeof(CauHoiThi), 2)]
    [InlineData(typeof(BiCamThi), 2)]
    [InlineData(typeof(LichSuGiaoDich), 2)]
    [InlineData(typeof(YeuCauThanhToan), 2)]
    [InlineData(typeof(VaiTroQuyen), 2)]
    [InlineData(typeof(BinhLuan), 3)]
    [InlineData(typeof(ThoiGianLamBai), 3)]
    [InlineData(typeof(ThongBao), 3)]
    [InlineData(typeof(LichSuTruyCap), 3)]
    [InlineData(typeof(CauTraLoi), 4)]
    public void KhoaChinhKep_DungSoCot(Type entity, int soCot)
    {
        using var ctx = TaoContext();
        var pk = ctx.Model.FindEntityType(entity)!.FindPrimaryKey()!;
        Assert.Equal(soCot, pk.Properties.Count);
    }

    [Fact]
    public void CauTraLoi_CoKhoaNgoaiKepTroVeCauHoiThi()
    {
        using var ctx = TaoContext();
        var fk = ctx.Model.FindEntityType(typeof(CauTraLoi))!
            .GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(CauHoiThi));
        Assert.Equal(new[] { "Stt", "MaPhong" }, fk.Properties.Select(p => p.Name));
    }

    [Theory]
    [InlineData("U000009", "U", 6, "U000010")]
    [InlineData(null, "L", 6, "L000001")]
    [InlineData("TB00099", "TB", 5, "TB00100")]
    public void TangMaDinhDang_SinhMaKeTiep(string? hienTai, string tienTo, int doDai, string mong)
    {
        Assert.Equal(mong, DayHocTrucTuyenContext.TangMaDinhDang(hienTai, tienTo, doDai));
    }
}
