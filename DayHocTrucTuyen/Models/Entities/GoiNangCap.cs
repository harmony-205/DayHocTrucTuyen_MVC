namespace DayHocTrucTuyen.Models.Entities;

public partial class GoiNangCap
{
    public string MaGoi { get; set; } = null!;

    public string TenGoi { get; set; } = null!;

    public decimal GiaTien { get; set; }

    /// <summary>
    /// Thời hạn hiệu lực tính theo tháng (VD: 1, 6, 12)
    /// </summary>
    public int HieuLuc { get; set; }

    public string? MoTa { get; set; }

    public virtual ICollection<TrangThaiNangCap> TrangThaiNangCaps { get; set; } = new List<TrangThaiNangCap>();
}
