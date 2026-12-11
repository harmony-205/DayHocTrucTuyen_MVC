using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Services;

public sealed class CourseService : ICourseService
{
    private readonly DayHocTrucTuyenContext _context;

    public CourseService(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    public async Task<LopHoc?> FindCourseAsync(string idOrAlias, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idOrAlias))
            return null;

        var key = idOrAlias.Trim();
        var query = _context.LopHocs
            .Include(l => l.MaNdNavigation)
            .Include(l => l.LopThuocTags)
                .ThenInclude(lt => lt.MaTagNavigation)
            .Include(l => l.HocSinhThuocLops)
                .ThenInclude(h => h.MaNdNavigation)
            .AsQueryable();

        if (asNoTracking)
            query = query.AsNoTrackingWithIdentityResolution();

        return await query.FirstOrDefaultAsync(l => l.MaLop == key || l.BiDanh == key, cancellationToken);
    }

    public async Task<NguoiDung?> FindUserByIdAsync(string maNd, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(maNd))
            return null;

        var query = _context.NguoiDungs.AsQueryable();
        if (asNoTracking)
            query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(u => u.MaNd == maNd, cancellationToken);
    }

    public async Task<ClassroomSidebarVM> BuildSidebarAsync(
        LopHoc lop,
        string maNd,
        bool laAdmin,
        CancellationToken cancellationToken = default)
    {
        var pinnedPosts = await _context.BaiDangs
            .AsNoTracking()
            .Where(b => b.MaLop == lop.MaLop && b.Ghim != null)
            .Include(b => b.Ghim)
            .OrderByDescending(b => b.Ghim!.ThoiGian)
            .ToListAsync(cancellationToken);

        var laChuLop = IsOwnerTeacher(lop, maNd);
        var laHocVien = IsEnrolledStudent(lop, maNd);

        return new ClassroomSidebarVM
        {
            LopHoc = lop,
            LaChuLop = laChuLop,
            LaChuLopHoacAdmin = laChuLop || laAdmin,
            LaThanhVien = laHocVien,
            DanhSachBaiGhim = pinnedPosts,
            DanhSachThanhVien = lop.HocSinhThuocLops
                .Where(h => h.MaNdNavigation != null && !string.Equals(h.MaNd, lop.MaNd, StringComparison.OrdinalIgnoreCase))
                .OrderBy(h => h.NgayThamGia)
                .Select(h => h.MaNdNavigation)
                .ToList()
        };
    }

    public bool IsOwnerTeacher(LopHoc lop, string? maNd)
    {
        if (lop == null || string.IsNullOrWhiteSpace(maNd))
            return false;

        return string.Equals(lop.MaNd, maNd, StringComparison.OrdinalIgnoreCase);
    }

    public bool IsEnrolledStudent(LopHoc lop, string? maNd)
    {
        if (lop == null || string.IsNullOrWhiteSpace(maNd))
            return false;

        return lop.HocSinhThuocLops.Any(h => string.Equals(h.MaNd, maNd, StringComparison.OrdinalIgnoreCase));
    }

    public bool CanManageCourse(LopHoc lop, string? maNd) => IsOwnerTeacher(lop, maNd);

    public bool CanTakeExamInCourse(LopHoc lop, string? maNd) =>
        IsEnrolledStudent(lop, maNd) && !IsOwnerTeacher(lop, maNd);

    public bool CanViewCourseExams(LopHoc lop, string? maNd, bool laAdmin) =>
        IsOwnerTeacher(lop, maNd) || IsEnrolledStudent(lop, maNd) || laAdmin;

    public (decimal GiaoVienNhan, decimal HeThongGiu) TinhChiaDoanhThu(decimal giaTien)
    {
        if (giaTien < 0)
            throw new ArgumentOutOfRangeException(nameof(giaTien), "Giá khóa học không được âm.");

        if (giaTien == 0)
            return (0m, 0m);

        var giaoVienNhan = Math.Round(giaTien * 0.90m, 0, MidpointRounding.AwayFromZero);
        var heThongGiu = giaTien - giaoVienNhan;
        return (giaoVienNhan, heThongGiu);
    }
}
