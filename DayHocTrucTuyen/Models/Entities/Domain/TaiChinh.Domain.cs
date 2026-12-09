using System.Globalization;

namespace DayHocTrucTuyen.Models.Entities;

public partial class ViNguoiDung
{
    public bool DuSoDu(decimal soTienCanChi) => TrangThai && SoDu >= soTienCanChi;

    public string DinhDangSoDu() =>
        string.Format(new CultureInfo("vi-VN"), "{0:N0} VNĐ", SoDu);

    public LichSuGiaoDich CongTien(decimal soTien, string ghiChu, DateTime? thoiGian = null)
    {
        if (soTien <= 0)
            throw new ArgumentOutOfRangeException(nameof(soTien), "Số tiền cộng vào ví phải lớn hơn 0.");

        SoDu += soTien;
        return new LichSuGiaoDich
        {
            MaNd = MaNd,
            ThoiGian = thoiGian ?? DateTime.Now,
            ThuVao = true,
            SoTien = soTien,
            SoDu = SoDu,
            GhiChu = ghiChu
        };
    }

    public LichSuGiaoDich TruTien(decimal soTien, string ghiChu, DateTime? thoiGian = null)
    {
        if (soTien <= 0)
            throw new ArgumentOutOfRangeException(nameof(soTien), "Số tiền trừ ví phải lớn hơn 0.");

        if (!TrangThai)
            throw new InvalidOperationException("Ví người dùng đang bị khóa.");

        if (SoDu < soTien)
            throw new InvalidOperationException("Số dư ví không đủ để thực hiện giao dịch.");

        SoDu -= soTien;
        return new LichSuGiaoDich
        {
            MaNd = MaNd,
            ThoiGian = thoiGian ?? DateTime.Now,
            ThuVao = false,
            SoTien = soTien,
            SoDu = SoDu,
            GhiChu = ghiChu
        };
    }
}

public partial class GoiNangCap
{
    public string DinhDangGiaTien() =>
        string.Format(new CultureInfo("vi-VN"), "{0:N0} VNĐ", GiaTien);

    public string DinhDangHieuLuc() =>
        HieuLuc == 12 ? "1 năm" : $"{HieuLuc} tháng";

    public string LayMauHeaderCss() => MaGoi.Trim().ToUpperInvariant() switch
    {
        "VIP" => "pricing-bg-blue",
        "SVIP" => "pricing-bg-purple",
        "PRE" or "PREMIUM" => "pricing-bg-red",
        _ => "pricing-bg-blue"
    };

    public string LayTieuDePhu() => MaGoi.Trim().ToUpperInvariant() switch
    {
        "VIP" => "Gói nâng cấp thân thiết",
        "SVIP" => "Gói nâng cấp tin cậy",
        "PRE" or "PREMIUM" => "Gói nâng cấp tri kỷ",
        _ => "Gói nâng cấp đặc quyền"
    };
}
