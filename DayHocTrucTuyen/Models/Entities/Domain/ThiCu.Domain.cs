namespace DayHocTrucTuyen.Models.Entities;

public partial class CauHoiThi
{
    /// <summary>
    /// Chuẩn hóa chuỗi đáp án (loại bỏ khoảng trắng thừa, viết hoa, sắp xếp thứ tự nếu nhiều lựa chọn như "c, a" -> "A,C").
    /// </summary>
    public static string ChuanHoaDapAn(string? dapAn)
    {
        if (string.IsNullOrWhiteSpace(dapAn))
            return string.Empty;

        var parts = dapAn
            .Split([',', ';', '|', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.ToUpperInvariant())
            .Distinct()
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();

        return string.Join(",", parts);
    }

    public bool KiemTraDapAnDung(string? dapAnHocSinh)
    {
        var chuanGoc = ChuanHoaDapAn(DapAn);
        var chuanTraLoi = ChuanHoaDapAn(dapAnHocSinh);
        if (string.IsNullOrEmpty(chuanGoc) || string.IsNullOrEmpty(chuanTraLoi))
            return false;

        return string.Equals(chuanGoc, chuanTraLoi, StringComparison.Ordinal);
    }
}

public partial class PhongThi
{
    public bool CoMatKhau => !string.IsNullOrWhiteSpace(MatKhau);

    public bool DangTrongThoiGianMo(DateTime? taiThoiDiem = null)
    {
        var now = taiThoiDiem ?? DateTime.Now;
        return now >= NgayMo && now <= NgayDong;
    }

    public bool BiCamThiBoiGiaoVien(string maNd) =>
        BiCamThis != null && BiCamThis.Any(b => b.MaNd == maNd);

    public int SoLuotDaLam(string maNd) =>
        ThoiGianLamBais?.Count(t => t.MaNd == maNd) ?? 0;

    public int SoLuotConLai(string maNd) =>
        Math.Max(0, LuotThi - SoLuotDaLam(maNd));

    /// <summary>
    /// Tính điểm thang 10 (làm tròn 2 chữ số thập phân) cho một lượt làm bài cụ thể của học viên.
    /// </summary>
    public double TinhDiemLanThi(string maNd, int lanThu, IEnumerable<CauTraLoi>? danhSachTraLoi = null)
    {
        if (CauHoiThis == null || CauHoiThis.Count == 0)
            return 0.0;

        var nguonTraLoi = danhSachTraLoi
            ?? CauHoiThis.SelectMany(q => q.CauTraLois ?? Enumerable.Empty<CauTraLoi>());

        var traLoiTheoCau = nguonTraLoi
            .Where(ans => ans.MaPhong == MaPhong && ans.MaNd == maNd && ans.LanThu == lanThu)
            .GroupBy(ans => ans.Stt)
            .ToDictionary(g => g.Key, g => g.Last().DapAn);

        int soCauDung = 0;
        foreach (var cauHoi in CauHoiThis)
        {
            if (traLoiTheoCau.TryGetValue(cauHoi.Stt, out var dapAnChon) && cauHoi.KiemTraDapAnDung(dapAnChon))
            {
                soCauDung++;
            }
        }

        return Math.Round((double)soCauDung / CauHoiThis.Count * 10.0, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Tính điểm cao nhất đạt được trong tất cả các lượt thi của học viên tại phòng thi này.
    /// </summary>
    public double TinhDiemCaoNhat(string maNd, IEnumerable<CauTraLoi>? danhSachTraLoi = null)
    {
        var cacLanThi = ThoiGianLamBais?
            .Where(t => t.MaNd == maNd)
            .Select(t => t.LanThu)
            .Distinct()
            .ToList() ?? new List<int>();

        if (cacLanThi.Count == 0 && danhSachTraLoi != null)
        {
            cacLanThi = danhSachTraLoi
                .Where(a => a.MaPhong == MaPhong && a.MaNd == maNd)
                .Select(a => a.LanThu)
                .Distinct()
                .ToList();
        }

        if (cacLanThi.Count == 0)
            return 0.0;

        return cacLanThi.Max(lan => TinhDiemLanThi(maNd, lan, danhSachTraLoi));
    }
}
