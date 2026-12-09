namespace DayHocTrucTuyen.Models.Entities;

public partial class Tag
{
    public string MaTag { get; set; } = null!;

    public string TenTag { get; set; } = null!;

    public virtual ICollection<LopThuocTag> LopThuocTags { get; set; } = new List<LopThuocTag>();
}
