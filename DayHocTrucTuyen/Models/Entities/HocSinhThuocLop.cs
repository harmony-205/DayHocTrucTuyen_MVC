namespace DayHocTrucTuyen.Models.Entities;

public partial class HocSinhThuocLop
{
    public string MaNd { get; set; } = null!;

    public string MaLop { get; set; } = null!;

    public DateTime NgayThamGia { get; set; } = DateTime.Now;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual LopHoc MaLopNavigation { get; set; } = null!;
}
