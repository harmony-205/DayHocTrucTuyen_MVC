using System.Security.Claims;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.ViewComponents;

public class AppHeaderViewComponent : ViewComponent
{
    private readonly DayHocTrucTuyenContext _context;

    public AppHeaderViewComponent(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var claimsPrincipal = HttpContext.User;
        if (claimsPrincipal?.Identity?.IsAuthenticated != true)
        {
            return View(new AppHeaderVM { IsAuthenticated = false });
        }

        var maNd = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maNd))
        {
            return View(new AppHeaderVM { IsAuthenticated = false });
        }

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstOrDefaultAsync(u => u.MaNd == maNd);

        if (user == null)
        {
            return View(new AppHeaderVM { IsAuthenticated = false });
        }

        var soLopThamGia = await _context.HocSinhThuocLops.CountAsync(x => x.MaNd == maNd);
        var soLopDay = await _context.LopHocs.CountAsync(x => x.MaNd == maNd);
        var soThongBaoChuaDoc = await _context.ThongBaos.CountAsync(x => x.MaNd == maNd && !x.TrangThai);
        var soTinNhanChuaDoc = await _context.TinNhans.CountAsync(x => x.NguoiNhan == maNd && !x.TrangThai);
        var thongBaoMoi = await _context.ThongBaos
            .AsNoTracking()
            .Where(x => x.MaNd == maNd)
            .OrderByDescending(x => x.ThoiGian)
            .Take(5)
            .ToListAsync();

        var vm = new AppHeaderVM
        {
            IsAuthenticated = true,
            MaNd = user.MaNd,
            HoTen = user.HoTen,
            Ten = user.Ten,
            AvatarUrl = user.LayUrlAvatar(),
            AvatarFrameCss = user.LayKhungAvatarCssClass(),
            LaAdmin = user.LaAdmin,
            LaGiaoVien = user.LaGiaoVien,
            SoLopHoatDong = soLopThamGia + soLopDay,
            SoThongBaoChuaDoc = soThongBaoChuaDoc,
            SoTinNhanChuaDoc = soTinNhanChuaDoc,
            ThongBaoGanDay = thongBaoMoi
        };

        return View(vm);
    }
}
