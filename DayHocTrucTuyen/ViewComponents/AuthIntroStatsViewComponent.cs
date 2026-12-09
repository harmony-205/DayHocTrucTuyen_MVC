using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.ViewModels.Layout;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.ViewComponents;

public class AuthIntroStatsViewComponent : ViewComponent
{
    private readonly DayHocTrucTuyenContext _context;

    public AuthIntroStatsViewComponent(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var vm = new AuthIntroStatsVM
        {
            TongThanhVien = await _context.NguoiDungs.CountAsync(),
            TongLopHoc = await _context.LopHocs.CountAsync()
        };

        return View(vm);
    }
}
