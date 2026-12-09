namespace DayHocTrucTuyen.Models.Entities;

public partial class TinNhan
{
    public int Id { get; set; }

    public string NguoiGui { get; set; } = null!;

    public string NguoiNhan { get; set; } = null!;

    public DateTime ThoiGian { get; set; } = DateTime.Now;

    public string NoiDung { get; set; } = null!;

    /// <summary>
    /// false: Chưa xem, true: Đã xem
    /// </summary>
    public bool TrangThai { get; set; }

    public virtual NguoiDung NguoiGuiNavigation { get; set; } = null!;

    public virtual NguoiDung NguoiNhanNavigation { get; set; } = null!;
}
