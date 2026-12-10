using System.Reflection;
using System.Security.Claims;
using DayHocTrucTuyen.Areas.Courses.Controllers;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Data;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;

namespace DayHocTrucTuyen.Tests;

public class CoursesClassroomTests
{
    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public FakeWebHostEnvironment()
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "DayHocTrucTuyen_CoursesTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            ContentRootPath = tempRoot;
            WebRootPath = Path.Combine(tempRoot, "wwwroot");
            Directory.CreateDirectory(WebRootPath);
        }

        public string ApplicationName { get; set; } = "DayHocTrucTuyen.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static DayHocTrucTuyenContext CreateContext()
    {
        var opts = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"CoursesTests_{Guid.NewGuid():N}")
            .Options;
        return new DayHocTrucTuyenContext(opts);
    }

    private static void AttachUserContext(Controller controller, string maNd, string roleClaim, bool ajax = true)
    {
        var httpContext = new DefaultHttpContext();
        if (ajax)
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            httpContext.Request.Headers["Accept"] = "application/json";
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, maNd),
            new Claim(ClaimTypes.Role, roleClaim)
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestCookie"));

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new DummyTempDataProvider());
    }

    private static async Task SeedCourseFixtureAsync(DayHocTrucTuyenContext ctx)
    {
        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );

        ctx.Tags.AddRange(
            new Tag { MaTag = "T01", TenTag = "Thiết kế web" },
            new Tag { MaTag = "T02", TenTag = "Lập trình .Net" },
            new Tag { MaTag = "T10", TenTag = "Trí tuệ nhân tạo" }
        );

        var teacherOwner = new NguoiDung
        {
            MaNd = "U000002",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Linh",
            Ten = "Tuyết",
            Email = "owner.teacher@test.local",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        teacherOwner.DatMatKhauMoi("123456");

        var otherTeacher = new NguoiDung
        {
            MaNd = "U000004",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Thu",
            Ten = "Hà",
            Email = "other.teacher@test.local",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        otherTeacher.DatMatKhauMoi("123456");

        var studentMember = new NguoiDung
        {
            MaNd = "U000003",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Ngô Minh",
            Ten = "Nguyệt",
            Email = "student.member@test.local",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        studentMember.DatMatKhauMoi("123456");

        var studentOutsider = new NguoiDung
        {
            MaNd = "U000005",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Nguyễn Nhật",
            Ten = "Duy",
            Email = "student.outsider@test.local",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        studentOutsider.DatMatKhauMoi("123456");

        ctx.NguoiDungs.AddRange(teacherOwner, otherTeacher, studentMember, studentOutsider);

        ctx.ViNguoiDungs.AddRange(
            new ViNguoiDung { MaNd = "U000002", SoDu = 50_000m, TrangThai = true, NgayMo = DateTime.Now },
            new ViNguoiDung { MaNd = "U000003", SoDu = 100_000m, TrangThai = true, NgayMo = DateTime.Now },
            new ViNguoiDung { MaNd = "U000005", SoDu = 20_000m, TrangThai = true, NgayMo = DateTime.Now }
        );

        ctx.LopHocs.Add(new LopHoc
        {
            MaLop = "L000001",
            MaNd = "U000002", // Chủ lớp là Teacher U000002
            TenLop = "AI và bạn",
            BiDanh = "ets-mcd-epp",
            GiaTien = 60_000m,
            MoTa = "Hướng dẫn tạo AI trò chuyện với Python",
            TrangThai = true,
            NgayTao = DateTime.Now.AddDays(-2)
        });

        ctx.LopThuocTags.Add(new LopThuocTag { MaLop = "L000001", MaTag = "T10" });

        // U000003 đã tham gia lớp L000001; U000005 chưa tham gia
        ctx.HocSinhThuocLops.Add(new HocSinhThuocLop
        {
            MaNd = "U000003",
            MaLop = "L000001",
            NgayThamGia = DateTime.Now.AddDays(-1)
        });

        ctx.BaiDangs.Add(new BaiDang
        {
            MaBai = "B000001",
            MaLop = "L000001",
            MaNd = "U000002",
            ThoiGian = DateTime.Now.AddHours(-3),
            NoiDung = "Bài giảng mở đầu khóa AI",
            TrangThai = true
        });

        await ctx.SaveChangesAsync();
        await DbInitializer.SeedRbacPermissionsAsync(ctx);
    }

    [Fact]
    public void Controllers_GanDungRbacPolicy_CoursesCreateVaCoursesEdit()
    {
        var createRoomAttr = typeof(RoomController)
            .GetMethod(nameof(RoomController.CreateRoom))!
            .GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(createRoomAttr);
        Assert.Equal(PermissionCodes.CoursesCreate, createRoomAttr!.Policy);

        var editRoomMethods = typeof(RoomController)
            .GetMethods()
            .Where(m => m.Name == nameof(RoomController.EditRoom))
            .ToList();
        Assert.Equal(2, editRoomMethods.Count);
        Assert.All(editRoomMethods, m =>
        {
            var attr = m.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(attr);
            Assert.Equal(PermissionCodes.CoursesEdit, attr!.Policy);
        });

        var setGhimAttr = typeof(PostController)
            .GetMethod(nameof(PostController.SetGhim))!
            .GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(setGhimAttr);
        Assert.Equal(PermissionCodes.CoursesEdit, setGhimAttr!.Policy);
    }

    [Fact]
    public async Task EditRoom_RowLevelSecurity_GiaoVienKhongPhaiChuLopBiTra403_ChuLopSuaThanhCong()
    {
        using var ctx = CreateContext();
        await SeedCourseFixtureAsync(ctx);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permService = new PermissionService(ctx, cache);
        var env = new FakeWebHostEnvironment();

        // 1. Giáo viên khác (U000004 có quyền courses.edit nhưng KHÔNG phải chủ lớp L000001) -> Phải trả 403 ForbidResult
        var nonOwnerController = new RoomController(ctx, permService, env);
        AttachUserContext(nonOwnerController, "U000004", RoleCodes.RoleNameTeacher, ajax: false);

        var getForbid = await nonOwnerController.EditRoom("L000001");
        Assert.IsType<ForbidResult>(getForbid);

        var postForbid = await nonOwnerController.EditRoom(new EditRoomVM
        {
            MaLop = "L000001",
            TenLop = "Bị chiếm quyền sửa",
            BiDanh = "hacked-alias",
            GiaTien = 0m
        });
        Assert.IsType<ForbidResult>(postForbid);

        var unchanged = await ctx.LopHocs.AsNoTracking().FirstAsync(l => l.MaLop == "L000001");
        Assert.Equal("AI và bạn", unchanged.TenLop);

        // 2. Đúng Giáo viên chủ lớp (U000002) -> GET trả View EditRoom (Màn 18) và POST lưu thành công
        var ownerController = new RoomController(ctx, permService, env);
        AttachUserContext(ownerController, "U000002", RoleCodes.RoleNameTeacher, ajax: false);

        var getOk = await ownerController.EditRoom("L000001");
        var viewRes = Assert.IsType<ViewResult>(getOk);
        Assert.Equal("EditRoom", viewRes.ViewName);

        var postOk = await ownerController.EditRoom(new EditRoomVM
        {
            MaLop = "L000001",
            TenLop = "AI và bạn (Bản nâng cấp)",
            BiDanh = "ai-va-ban-v2",
            GiaTien = 80_000m,
            MoTa = "Mô tả mới",
            SelectedTagIds = new List<string> { "T01", "T02" }
        });
        var redirect = Assert.IsType<RedirectResult>(postOk);
        Assert.Equal("/courses/room/detail/ai-va-ban-v2", redirect.Url);

        var updated = await ctx.LopHocs.Include(l => l.LopThuocTags).FirstAsync(l => l.MaLop == "L000001");
        Assert.Equal("AI và bạn (Bản nâng cấp)", updated.TenLop);
        Assert.Equal(80_000m, updated.GiaTien);
        Assert.Equal(2, updated.LopThuocTags.Count);
    }

    [Fact]
    public async Task SetGhim_RowLevelSecurity_SaiChuLopTra403_DungChuLopGhimVaBoGhimThanhCong()
    {
        using var ctx = CreateContext();
        await SeedCourseFixtureAsync(ctx);
        var env = new FakeWebHostEnvironment();

        // 1. Giáo viên khác (U000004) cố ghim bài B000001 của lớp U000002 -> Trả 403 ForbidResult
        var nonOwnerPostCtrl = new PostController(ctx, env);
        AttachUserContext(nonOwnerPostCtrl, "U000004", RoleCodes.RoleNameTeacher);

        var forbidPin = await nonOwnerPostCtrl.SetGhim("B000001");
        Assert.IsType<ForbidResult>(forbidPin);
        Assert.False(await ctx.Ghims.AnyAsync(g => g.MaBai == "B000001"));

        // 2. Chủ lớp (U000002) ghim bài -> Thành công, gọi lần 2 -> Bỏ ghim
        var ownerPostCtrl = new PostController(ctx, env);
        AttachUserContext(ownerPostCtrl, "U000002", RoleCodes.RoleNameTeacher);

        var pinRes = await ownerPostCtrl.SetGhim("B000001");
        Assert.IsType<JsonResult>(pinRes);
        Assert.True(await ctx.Ghims.AnyAsync(g => g.MaBai == "B000001"));

        var unpinRes = await ownerPostCtrl.SetGhim("B000001");
        Assert.IsType<JsonResult>(unpinRes);
        Assert.False(await ctx.Ghims.AnyAsync(g => g.MaBai == "B000001"));
    }

    [Fact]
    public async Task DetailVaSetJoinRoom_Man16SangMan17_ChiaDoanhThu90PhanTramChoGiaoVien()
    {
        using var ctx = CreateContext();
        await SeedCourseFixtureAsync(ctx);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permService = new PermissionService(ctx, cache);
        var env = new FakeWebHostEnvironment();

        var studentCtrl = new RoomController(ctx, permService, env);
        AttachUserContext(studentCtrl, "U000005", RoleCodes.RoleNameStudent);

        // 1. U000005 chưa tham gia lớp -> Xem Detail nhận Màn 16 (DetailGuest)
        var guestView = Assert.IsType<ViewResult>(await studentCtrl.Detail("ets-mcd-epp"));
        Assert.Equal("DetailGuest", guestView.ViewName);

        // 2. Ví U000005 đang chỉ có 20.000 < học phí 60.000 -> Tham gia bị từ chối BadRequest
        var insufficientRes = await studentCtrl.SetJoinRoom("L000001");
        Assert.IsType<BadRequestObjectResult>(insufficientRes);

        // 3. Nạp thêm lên 100.000 VNĐ rồi tham gia lớp 60.000 VNĐ -> Học viên còn 40.000, GV nhận thêm 54.000 (90%) -> GV = 104.000
        var viStudent = await ctx.ViNguoiDungs.FirstAsync(v => v.MaNd == "U000005");
        viStudent.SoDu = 100_000m;
        await ctx.SaveChangesAsync();

        var joinOk = await studentCtrl.SetJoinRoom("L000001");
        Assert.IsType<JsonResult>(joinOk);

        var viStudentAfter = await ctx.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000005");
        var viTeacherAfter = await ctx.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000002");

        Assert.Equal(40_000m, viStudentAfter.SoDu);
        Assert.Equal(104_000m, viTeacherAfter.SoDu);
        Assert.True(await ctx.HocSinhThuocLops.AnyAsync(h => h.MaNd == "U000005" && h.MaLop == "L000001"));

        // 4. Xem lại Detail -> Chuyển sang Màn 17 (Detail bảng tin 3 cột)
        var memberView = Assert.IsType<ViewResult>(await studentCtrl.Detail("ets-mcd-epp"));
        Assert.Equal("Detail", memberView.ViewName);
    }

    [Fact]
    public async Task PostCommentLikeRatingVaReport_KiemTraThanhVienLopVaNghiepVu()
    {
        using var ctx = CreateContext();
        await SeedCourseFixtureAsync(ctx);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permService = new PermissionService(ctx, cache);
        var env = new FakeWebHostEnvironment();

        // 1. Học sinh ngoài lớp (U000005) cố đăng bài vào L000001 -> Trả 403 ForbidResult
        var outsiderPostCtrl = new PostController(ctx, env);
        AttachUserContext(outsiderPostCtrl, "U000005", RoleCodes.RoleNameStudent);
        var outsiderPostRes = await outsiderPostCtrl.CreatePost(new CreatePostInputVM
        {
            MaLop = "L000001",
            NoiDung = "Đăng chui khi chưa tham gia lớp"
        });
        Assert.IsType<ForbidResult>(outsiderPostRes);

        // 2. Thành viên lớp (U000003) đăng bài -> Tạo bài B000002 + gửi thông báo cho chủ lớp U000002
        var memberPostCtrl = new PostController(ctx, env);
        AttachUserContext(memberPostCtrl, "U000003", RoleCodes.RoleNameStudent);
        var createPostRes = await memberPostCtrl.CreatePost(new CreatePostInputVM
        {
            MaLop = "L000001",
            NoiDung = "Em nộp bài thảo luận buổi 1 ạ!"
        });
        Assert.IsType<JsonResult>(createPostRes);
        Assert.True(await ctx.BaiDangs.AnyAsync(b => b.MaBai == "B000002"));
        Assert.True(await ctx.ThongBaos.AnyAsync(t => t.MaNd == "U000002" && t.LoaiTb == "POST"));

        // 3. Thả tim & bình luận trên bài B000001
        await memberPostCtrl.SetLikePost("B000001");
        Assert.Equal(1, await ctx.CamXucs.CountAsync(c => c.MaBai == "B000001"));

        var commentRes = await memberPostCtrl.CreateComment(new CreateCommentInputVM
        {
            MaBai = "B000001",
            NoiDung = "Bài giảng rất dễ hiểu ạ!"
        });
        Assert.IsType<JsonResult>(commentRes);
        Assert.Equal(1, await ctx.BinhLuans.CountAsync(c => c.MaBai == "B000001"));

        // 4. Học sinh thành viên đánh giá 5 sao & gửi báo cáo vi phạm
        var memberRoomCtrl = new RoomController(ctx, permService, env);
        AttachUserContext(memberRoomCtrl, "U000003", RoleCodes.RoleNameStudent);
        var ratingRes = await memberRoomCtrl.Rating(new RatingRoomInputVM
        {
            MaLop = "L000001",
            MucDo = 5,
            GhiChu = "Lớp học chất lượng!"
        });
        Assert.IsType<JsonResult>(ratingRes);
        Assert.Equal(1, await ctx.DanhGiaLops.CountAsync(d => d.MaLop == "L000001" && d.MucDo == 5));

        var reportCtrl = new ReportController(ctx);
        AttachUserContext(reportCtrl, "U000003", RoleCodes.RoleNameStudent);
        var reportRes = await reportCtrl.CreateReport(new CreateReportInputVM
        {
            ChiMuc = "/courses/room/detail/ets-mcd-epp",
            NoiDung = "Phát hiện bình luận spam quảng cáo"
        });
        Assert.IsType<JsonResult>(reportRes);
        Assert.True(await ctx.BaoCaos.AnyAsync(b => b.MaBaoCao == "BC000001"));
    }
}
