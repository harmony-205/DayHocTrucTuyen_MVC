using System.Globalization;

namespace DayHocTrucTuyen.Models.Entities;

public partial class LopHoc
{
    public const decimal TyLeChiaDoanhThuGiaoVien = 0.90m;

    public bool LaMienPhi => GiaTien <= 0;

    /// <summary>
    /// Định dạng hiển thị học phí lớp học ("Miễn phí" hoặc "60.000 VNĐ").
    /// </summary>
    public string DinhDangGiaTien()
    {
        if (LaMienPhi)
            return "Miễn phí";

        return string.Format(new CultureInfo("vi-VN"), "{0:N0} VNĐ", GiaTien);
    }

    /// <summary>
    /// Phân nhóm mức giá lớp học phục vụ lọc & thống kê.
    /// </summary>
    public string PhanNhomGia()
    {
        if (GiaTien <= 0) return "Miễn phí";
        if (GiaTien <= 100_000m) return "Phổ thông";
        if (GiaTien <= 500_000m) return "Tiêu chuẩn";
        return "Chuyên sâu";
    }

    /// <summary>
    /// Tính số tiền Giáo viên chủ lớp thực nhận (90% học phí) khi học viên ghi danh.
    /// </summary>
    public decimal TinhDoanhThuGiaoVien()
    {
        if (LaMienPhi) return 0m;
        return Math.Round(GiaTien * TyLeChiaDoanhThuGiaoVien, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Phí duy trì nền tảng hệ thống giữ lại (10% học phí).
    /// </summary>
    public decimal TinhPhiNenTang()
    {
        if (LaMienPhi) return 0m;
        return GiaTien - TinhDoanhThuGiaoVien();
    }

    public double TinhDiemDanhGiaTrungBinh()
    {
        if (DanhGiaLops == null || DanhGiaLops.Count == 0)
            return 0.0;

        return Math.Round(DanhGiaLops.Average(d => d.MucDo), 1);
    }

    public string LayUrlAnhBia() =>
        string.IsNullOrWhiteSpace(ImgBia) ? "/images/default-course.svg" : ImgBia;

    /// <summary>
    /// Sinh mã bí danh lớp học định dạng xxx-xxx-xxx (ví dụ: ets-mcd-epp).
    /// </summary>
    public static string SinhBiDanhNgauNhien()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz";
        Span<char> buffer = stackalloc char[11];
        for (int i = 0; i < 11; i++)
        {
            buffer[i] = (i == 3 || i == 7) ? '-' : chars[Random.Shared.Next(chars.Length)];
        }
        return new string(buffer);
    }
}
