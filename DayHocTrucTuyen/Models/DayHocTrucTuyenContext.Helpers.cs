using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Models;

public partial class DayHocTrucTuyenContext
{
    public async Task<string> SinhMaNguoiDungMoiAsync()
    {
        var maxCode = await NguoiDungs
            .Where(u => u.MaNd.StartsWith("U"))
            .Select(u => u.MaNd)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "U", 6);
    }

    public async Task<string> SinhMaLopMoiAsync()
    {
        var maxCode = await LopHocs
            .Where(l => l.MaLop.StartsWith("L"))
            .Select(l => l.MaLop)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "L", 6);
    }

    public async Task<string> SinhMaBaiDangMoiAsync()
    {
        var maxCode = await BaiDangs
            .Where(b => b.MaBai.StartsWith("B"))
            .Select(b => b.MaBai)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "B", 6);
    }

    public async Task<string> SinhMaPhongThiMoiAsync()
    {
        var maxCode = await PhongThis
            .Where(p => p.MaPhong.StartsWith("P"))
            .Select(p => p.MaPhong)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "P", 6);
    }

    public async Task<string> SinhMaThongBaoMoiAsync()
    {
        var maxCode = await ThongBaos
            .Where(t => t.MaTb.StartsWith("TB"))
            .Select(t => t.MaTb)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "TB", 5);
    }

    public async Task<string> SinhMaDanhGiaMoiAsync()
    {
        var maxCode = await DanhGiaLops
            .Where(d => d.MaDg.StartsWith("DG"))
            .Select(d => d.MaDg)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "DG", 6);
    }

    public async Task<string> SinhMaBaoCaoMoiAsync()
    {
        var maxCode = await BaoCaos
            .Where(b => b.MaBaoCao.StartsWith("BC"))
            .Select(b => b.MaBaoCao)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "BC", 6);
    }

    public async Task<string> SinhMaYeuThichMoiAsync()
    {
        var maxCode = await ThichTrangs
            .Where(t => t.MaYt.StartsWith("YT"))
            .Select(t => t.MaYt)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "YT", 6);
    }

    public async Task<string> SinhMaXemTrangMoiAsync()
    {
        var maxCode = await XemTrangs
            .Where(x => x.MaXt.StartsWith("XT"))
            .Select(x => x.MaXt)
            .OrderByDescending(code => code.Length)
            .ThenByDescending(code => code)
            .FirstOrDefaultAsync();

        return TangMaDinhDang(maxCode, "XT", 6);
    }

    public static string TangMaDinhDang(string? maHienTai, string tienTo, int doDaiSo)
    {
        if (string.IsNullOrWhiteSpace(maHienTai) || maHienTai.Length <= tienTo.Length)
            return $"{tienTo}{1.ToString($"D{doDaiSo}")}";

        var phanSo = maHienTai[tienTo.Length..];
        if (int.TryParse(phanSo, out int soHienTai))
            return $"{tienTo}{(soHienTai + 1).ToString($"D{doDaiSo}")}";

        return $"{tienTo}{1.ToString($"D{doDaiSo}")}";
    }
}