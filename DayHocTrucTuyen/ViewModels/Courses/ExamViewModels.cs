using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;

namespace DayHocTrucTuyen.ViewModels.Courses;

public sealed record ExamOptionVM(string Key, string Text);

public static class ExamQuestionParser
{
    private static readonly Regex OptionLineRegex = new(
        @"^\s*([A-Fa-f])\s*[\.\)\:]\s*(.+)$",
        RegexOptions.Compiled);

    public static (string Stem, List<ExamOptionVM> Options) Parse(string? rawQuestion)
    {
        if (string.IsNullOrWhiteSpace(rawQuestion))
            return (string.Empty, new List<ExamOptionVM>());

        var lines = rawQuestion.Replace("\r\n", "\n").Split('\n');
        var stemLines = new List<string>();
        var options = new List<ExamOptionVM>();

        foreach (var rawLine in lines)
        {
            var match = OptionLineRegex.Match(rawLine);
            if (match.Success)
            {
                var key = match.Groups[1].Value.ToUpperInvariant();
                var text = match.Groups[2].Value.Trim();
                options.Add(new ExamOptionVM(key, text));
            }
            else if (options.Count == 0)
            {
                stemLines.Add(rawLine);
            }
            else if (!string.IsNullOrWhiteSpace(rawLine))
            {
                // Nối thêm dòng phụ vào phương án gần nhất
                var last = options[^1];
                options[^1] = last with { Text = $"{last.Text}\n{rawLine.Trim()}" };
            }
        }

        if (options.Count == 0)
        {
            options.AddRange(new[]
            {
                new ExamOptionVM("A", "Phương án A"),
                new ExamOptionVM("B", "Phương án B"),
                new ExamOptionVM("C", "Phương án C"),
                new ExamOptionVM("D", "Phương án D")
            });
        }

        return (string.Join("\n", stemLines).Trim(), options);
    }

    public static string Compose(string stem, string? optionA, string? optionB, string? optionC, string? optionD)
    {
        var lines = new List<string> { stem.Trim() };
        if (!string.IsNullOrWhiteSpace(optionA)) lines.Add($"A. {optionA.Trim()}");
        if (!string.IsNullOrWhiteSpace(optionB)) lines.Add($"B. {optionB.Trim()}");
        if (!string.IsNullOrWhiteSpace(optionC)) lines.Add($"C. {optionC.Trim()}");
        if (!string.IsNullOrWhiteSpace(optionD)) lines.Add($"D. {optionD.Trim()}");
        return string.Join("\n", lines);
    }
}

public class ExamSummaryItemVM
{
    public string MaPhong { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public DateTime NgayMo { get; set; }
    public DateTime NgayDong { get; set; }
    public int ThoiLuong { get; set; }
    public int LuotThi { get; set; }
    public bool XemLai { get; set; }
    public bool CoMatKhau { get; set; }
    public int SoCauHoi { get; set; }
    public int SoLuotNopBai { get; set; }

    // Trạng thái theo thời gian thực
    public bool DangMo { get; set; }
    public bool ChuaMo { get; set; }
    public bool DaDong { get; set; }

    // Trạng thái cá nhân học viên
    public bool BiCamThi { get; set; }
    public string? LyDoCamThi { get; set; }
    public int SoLuotDaLam { get; set; }
    public int SoLuotConLai { get; set; }
    public bool CoLuotDangLam { get; set; }
    public int? LanDangLam { get; set; }
    public double? DiemCaoNhat { get; set; }
    public int? LanThiGanNhatDaNop { get; set; }
}

public class ExamListVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public bool LaChuLop { get; set; }
    public bool LaHocVien { get; set; }
    public bool LaAdmin { get; set; }
    public List<ExamSummaryItemVM> DanhSachPhongThi { get; set; } = new();
    public ClassroomSidebarVM Sidebar { get; set; } = null!;
}

public class ExamQuestionManageItemVM
{
    public int Stt { get; set; }
    public string MaPhong { get; set; } = string.Empty;
    public string RawCauHoi { get; set; } = string.Empty;
    public string Stem { get; set; } = string.Empty;
    public List<ExamOptionVM> Options { get; set; } = new();
    public string DapAn { get; set; } = string.Empty;
    public string? LoiGiai { get; set; }
}

public class ExamManageVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public PhongThi PhongThi { get; set; } = null!;
    public List<ExamQuestionManageItemVM> DanhSachCauHoi { get; set; } = new();
    public int TongLuotDaThi { get; set; }
    public int SoHocVienBiCam { get; set; }
    public ClassroomSidebarVM Sidebar { get; set; } = null!;
}

public class StudentAttemptSummaryVM
{
    public int LanThu { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime? KetThuc { get; set; }
    public bool DaNopBai => KetThuc.HasValue;
    public double DiemSo { get; set; }
    public int SoCauDung { get; set; }
    public int TongSoCau { get; set; }
}

public class PreExamVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public PhongThi PhongThi { get; set; } = null!;
    public int SoCauHoi { get; set; }
    public bool DangMo { get; set; }
    public bool ChuaMo { get; set; }
    public bool DaDong { get; set; }
    public bool BiCamThi { get; set; }
    public string? LyDoCamThi { get; set; }
    public int SoLuotDaLam { get; set; }
    public int SoLuotConLai { get; set; }
    public int? LanDangLam { get; set; }
    public double? DiemCaoNhat { get; set; }
    public bool CoTheBatDau => LopHoc.TrangThai && DangMo && !BiCamThi && SoCauHoi > 0 && (LanDangLam.HasValue || SoLuotConLai > 0);
    public List<StudentAttemptSummaryVM> LichSuLamBai { get; set; } = new();
    public ClassroomSidebarVM Sidebar { get; set; } = null!;
}

/// <summary>
/// Câu hỏi gửi ra giao diện làm bài (TUYỆT ĐỐI không chứa đáp án đúng hoặc lời giải).
/// </summary>
public class WorkExamQuestionVM
{
    public int Stt { get; set; }
    public string Stem { get; set; } = string.Empty;
    public List<ExamOptionVM> Options { get; set; } = new();
    public bool LaChonNhieu { get; set; }
    public string? DapAnDaChon { get; set; }
}

public class WorkExamVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public PhongThi PhongThi { get; set; } = null!;
    public int LanThu { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime HanNopBai { get; set; }
    public int SoGiayConLai { get; set; }
    public List<WorkExamQuestionVM> DanhSachCauHoi { get; set; } = new();
}

public class ReviewQuestionItemVM
{
    public int Stt { get; set; }
    public string Stem { get; set; } = string.Empty;
    public List<ExamOptionVM> Options { get; set; } = new();
    public string? DapAnHocSinh { get; set; }
    public string DapAnDung { get; set; } = string.Empty;
    public string? LoiGiai { get; set; }
    public bool TraLoiDung { get; set; }
}

public class ViewExamResultVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public PhongThi PhongThi { get; set; } = null!;
    public NguoiDung HocSinh { get; set; } = null!;
    public bool LaChuLopXem { get; set; }
    public int LanThu { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime KetThuc { get; set; }
    public double DiemSo { get; set; }
    public int SoCauDung { get; set; }
    public int SoCauSai { get; set; }
    public int SoCauBoTrong { get; set; }
    public int TongSoCau { get; set; }
    public bool ChoPhepXemChiTiet { get; set; }
    public List<StudentAttemptSummaryVM> TatCaLanThi { get; set; } = new();
    public List<ReviewQuestionItemVM> ChiTietCauHoi { get; set; } = new();
}

public class StudentPointRowVM
{
    public string MaNd { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = "/images/default-avatar.svg";
    public int SoLuotDaThi { get; set; }
    public double? DiemCaoNhat { get; set; }
    public double? DiemGanNhat { get; set; }
    public int? LanThiCaoNhat { get; set; }
    public DateTime? LanNopGanNhat { get; set; }
    public bool BiCamThi { get; set; }
    public string? LyDoCamThi { get; set; }
}

public class ExamPointBoardVM
{
    public LopHoc LopHoc { get; set; } = null!;
    public PhongThi PhongThi { get; set; } = null!;
    public int TongHocVienLop { get; set; }
    public int SoHocVienDaThi { get; set; }
    public double DiemTrungBinhLop { get; set; }
    public double DiemCaoNhatLop { get; set; }
    public int SoHocVienBiCam { get; set; }
    public List<StudentPointRowVM> BangDiem { get; set; } = new();
    public ClassroomSidebarVM Sidebar { get; set; } = null!;
}

// ==================== REQUEST INPUT DTOs ====================

public class CreateExamInputVM
{
    [Required]
    public string MaLop { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng thi.")]
    [StringLength(150)]
    public string TenPhong { get; set; } = string.Empty;

    [StringLength(50)]
    public string? MatKhau { get; set; }

    [Required]
    public DateTime NgayMo { get; set; } = DateTime.Now;

    [Required]
    public DateTime NgayDong { get; set; } = DateTime.Now.AddDays(7);

    [Range(1, 360, ErrorMessage = "Thời lượng thi phải từ 1 đến 360 phút.")]
    public int ThoiLuong { get; set; } = 30;

    [Range(1, 100, ErrorMessage = "Số lượt thi phải từ 1 đến 100.")]
    public int LuotThi { get; set; } = 1;

    public bool XemLai { get; set; } = true;
}

public class EditExamInputVM
{
    [Required]
    public string MaPhong { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng thi.")]
    [StringLength(150)]
    public string TenPhong { get; set; } = string.Empty;

    [StringLength(50)]
    public string? MatKhau { get; set; }

    [Required]
    public DateTime NgayMo { get; set; }

    [Required]
    public DateTime NgayDong { get; set; }

    [Range(1, 360)]
    public int ThoiLuong { get; set; } = 30;

    [Range(1, 100)]
    public int LuotThi { get; set; } = 1;

    public bool XemLai { get; set; } = true;
}

public class SaveQuestionInputVM
{
    [Required]
    public string MaPhong { get; set; } = string.Empty;

    public int Stt { get; set; }

    /// <summary>
    /// Nội dung câu hỏi đầy đủ (tùy chọn nếu gửi dạng ghép sẵn) hoặc phần đề bài (Stem).
    /// </summary>
    public string? CauHoi { get; set; }

    public string? OptionA { get; set; }
    public string? OptionB { get; set; }
    public string? OptionC { get; set; }
    public string? OptionD { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn đáp án đúng (VD: A hoặc A,C).")]
    [StringLength(50)]
    public string DapAn { get; set; } = string.Empty;

    public string? LoiGiai { get; set; }
}

public class StartExamInputVM
{
    [Required]
    public string MaPhong { get; set; } = string.Empty;

    public string? MatKhau { get; set; }
}

public class SaveAnswerInputVM
{
    [Required]
    public string MaPhong { get; set; } = string.Empty;

    public int LanThu { get; set; }

    public int Stt { get; set; }

    public string? DapAn { get; set; }
}

public class ToggleBanInputVM
{
    [Required]
    public string MaPhong { get; set; } = string.Empty;

    [Required]
    public string MaNd { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LyDo { get; set; }
}
