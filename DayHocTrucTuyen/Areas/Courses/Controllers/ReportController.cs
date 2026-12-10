using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayHocTrucTuyen.Areas.Courses.Controllers;

[Area("Courses")]
[Authorize]
public class ReportController : Controller
{
    private readonly DayHocTrucTuyenContext _context;

    public ReportController(DayHocTrucTuyenContext context)
    {
        _context = context;
    }

    private bool IsAjaxRequest()
    {
        if (Request?.Headers == null)
            return false;

        return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers.Accept.Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase));
    }

    [HttpPost("/courses/report/createReport")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermissionCodes.ReportsCreate)]
    public async Task<IActionResult> CreateReport([FromForm] CreateReportInputVM input)
    {
        var maNd = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maNd))
            return Challenge();

        if (string.IsNullOrWhiteSpace(input.ChiMuc) || string.IsNullOrWhiteSpace(input.NoiDung))
        {
            var errMsg = "Vui lòng nhập đầy đủ đối tượng và nội dung báo cáo vi phạm.";
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = errMsg });

            TempData["ErrorMessage"] = errMsg;
            return Redirect("/courses/room");
        }

        var maBaoCao = await _context.SinhMaBaoCaoMoiAsync();
        var baoCao = new BaoCao
        {
            MaBaoCao = maBaoCao,
            MaNd = maNd,
            ThoiGian = DateTime.UtcNow,
            ChiMuc = input.ChiMuc.Trim(),
            NoiDung = input.NoiDung.Trim(),
            GhiChu = string.IsNullOrWhiteSpace(input.GhiChu) ? null : input.GhiChu.Trim()
        };

        _context.BaoCaos.Add(baoCao);
        await _context.SaveChangesAsync();

        const string successMsg = "Đã gửi báo cáo vi phạm tới Quản trị viên. Cảm ơn phản hồi của bạn!";
        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true,
                maBaoCao,
                message = successMsg
            });
        }

        TempData["SuccessMessage"] = successMsg;
        return Redirect("/courses/room");
    }
}
