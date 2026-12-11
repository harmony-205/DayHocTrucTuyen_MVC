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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Tests;

public class ExamControllerTests
{
    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static DayHocTrucTuyenContext CreateContext()
    {
        var opts = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"ExamTests_{Guid.NewGuid():N}")
            .Options;
        return new DayHocTrucTuyenContext(opts);
    }

    private static ExamController CreateExamController(DayHocTrucTuyenContext ctx)
    {
        var clock = new SystemDateTimeProvider();
        var courseService = new CourseService(ctx);
        var examService = new ExamService(ctx, courseService, clock);
        return new ExamController(examService, courseService, clock);
    }

    private static void AttachUser(Controller controller, string maNd, string roleClaim, bool ajax = true)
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

    private static async Task SeedExamFixtureAsync(DayHocTrucTuyenContext ctx)
    {
        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );

        var ownerTeacher = new NguoiDung
        {
            MaNd = "U000002",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Linh",
            Ten = "Tuyết",
            Email = "owner@exam.test",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        ownerTeacher.DatMatKhauMoi("123456");

        var otherTeacher = new NguoiDung
        {
            MaNd = "U000004",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Thu",
            Ten = "Hà",
            Email = "other@exam.test",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        otherTeacher.DatMatKhauMoi("123456");

        var enrolledStudentA = new NguoiDung
        {
            MaNd = "U000003",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Ngô Minh",
            Ten = "Nguyệt",
            Email = "studentA@exam.test",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        enrolledStudentA.DatMatKhauMoi("123456");

        var enrolledStudentB = new NguoiDung
        {
            MaNd = "U000007",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Trần Hoàng",
            Ten = "Nam",
            Email = "studentB@exam.test",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        enrolledStudentB.DatMatKhauMoi("123456");

        var outsiderStudent = new NguoiDung
        {
            MaNd = "U000005",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Nguyễn Nhật",
            Ten = "Duy",
            Email = "outsider@exam.test",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        outsiderStudent.DatMatKhauMoi("123456");

        ctx.NguoiDungs.AddRange(ownerTeacher, otherTeacher, enrolledStudentA, enrolledStudentB, outsiderStudent);

        ctx.LopHocs.Add(new LopHoc
        {
            MaLop = "L000001",
            MaNd = "U000002",
            TenLop = "Lập Trình Web Nâng Cao",
            BiDanh = "web-nang-cao",
            GiaTien = 0m,
            TrangThai = true,
            NgayTao = DateTime.Now.AddDays(-5)
        });

        ctx.HocSinhThuocLops.AddRange(
            new HocSinhThuocLop { MaNd = "U000003", MaLop = "L000001", NgayThamGia = DateTime.Now.AddDays(-3) },
            new HocSinhThuocLop { MaNd = "U000007", MaLop = "L000001", NgayThamGia = DateTime.Now.AddDays(-2) }
        );

        ctx.PhongThis.Add(new PhongThi
        {
            MaPhong = "P000001",
            MaLop = "L000001",
            TenPhong = "Kiểm tra giữa kỳ ASP.NET Core",
            MatKhau = "pass123",
            NgayTao = DateTime.Now.AddDays(-2),
            NgayMo = DateTime.Now.AddHours(-1),
            NgayDong = DateTime.Now.AddDays(3),
            LuotThi = 1,
            XemLai = true,
            ThoiLuong = 30
        });

        ctx.CauHoiThis.AddRange(
            new CauHoiThi
            {
                Stt = 1,
                MaPhong = "P000001",
                CauHoi = "Phương thức cấu hình khóa chính kép?\nA. OnConfiguring\nB. OnModelCreating\nC. SaveChanges\nD. EnsureCreated",
                DapAn = "B",
                LoiGiai = "OnModelCreating sử dụng Fluent API."
            },
            new CauHoiThi
            {
                Stt = 2,
                MaPhong = "P000001",
                CauHoi = "Công nghệ WebSocket real-time trong ASP.NET Core?\nA. EF Core\nB. SignalR\nC. Razor\nD. Blazor",
                DapAn = "B",
                LoiGiai = "ASP.NET Core SignalR."
            }
        );

        await ctx.SaveChangesAsync();
        await DbInitializer.SeedRbacPermissionsAsync(ctx);
    }

    [Fact]
    public void ExamController_GanDungRbacPolicyChoTungAction()
    {
        static string? GetPolicy(string methodName) =>
            typeof(ExamController).GetMethod(methodName)!.GetCustomAttribute<AuthorizeAttribute>()?.Policy;

        Assert.Equal(PermissionCodes.CoursesView, GetPolicy(nameof(ExamController.List)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.Manage)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.CreateExam)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.EditExam)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.CreateQuest)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.EditQuest)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.GetQuestEdit)));
        Assert.Equal(PermissionCodes.ExamsManage, GetPolicy(nameof(ExamController.SetBanned)));

        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.PreExam)));
        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.KtMatKhau)));
        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.SetWorkExam)));
        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.WorkExam)));
        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.SetDapAnThi)));
        Assert.Equal(PermissionCodes.ExamsTake, GetPolicy(nameof(ExamController.SetEndExam)));

        Assert.Equal(PermissionCodes.GradesView, GetPolicy(nameof(ExamController.ViewExam)));
        Assert.Equal(PermissionCodes.GradesEdit, GetPolicy(nameof(ExamController.GetPointExam)));
    }

    [Fact]
    public async Task RowLevelSecurity_GiaoVienKhacKhongPhaiChuLopBiTra403KhiQuanLyDe()
    {
        using var ctx = CreateContext();
        await SeedExamFixtureAsync(ctx);

        // Giáo viên U000004 (KHÔNG phải chủ lớp L000001) -> Mọi thao tác quản lý đề đều trả 403 ForbidResult
        var otherCtrl = CreateExamController(ctx);
        AttachUser(otherCtrl, "U000004", RoleCodes.RoleNameTeacher);

        Assert.IsType<ForbidResult>(await otherCtrl.Manage("P000001"));
        Assert.IsType<ForbidResult>(await otherCtrl.CreateExam(new CreateExamInputVM
        {
            MaLop = "L000001",
            TenPhong = "Đề tạo chui",
            NgayMo = DateTime.Now,
            NgayDong = DateTime.Now.AddDays(1),
            ThoiLuong = 15,
            LuotThi = 1
        }));
        Assert.IsType<ForbidResult>(await otherCtrl.EditExam(new EditExamInputVM
        {
            MaPhong = "P000001",
            TenPhong = "Sửa chui",
            NgayMo = DateTime.Now,
            NgayDong = DateTime.Now.AddDays(1),
            ThoiLuong = 15,
            LuotThi = 1
        }));
        Assert.IsType<ForbidResult>(await otherCtrl.CreateQuest(new SaveQuestionInputVM
        {
            MaPhong = "P000001",
            CauHoi = "Câu hỏi chui",
            OptionA = "A",
            OptionB = "B",
            DapAn = "A"
        }));
        Assert.IsType<ForbidResult>(await otherCtrl.EditQuest(new SaveQuestionInputVM
        {
            MaPhong = "P000001",
            Stt = 1,
            CauHoi = "Sửa câu 1",
            DapAn = "A"
        }));
        Assert.IsType<ForbidResult>(await otherCtrl.GetQuestEdit("P000001", 1));
        Assert.IsType<ForbidResult>(await otherCtrl.GetPointExam("P000001"));
        Assert.IsType<ForbidResult>(await otherCtrl.SetBanned(new ToggleBanInputVM
        {
            MaPhong = "P000001",
            MaNd = "U000003",
            LyDo = "Cấm chui"
        }));
    }

    [Fact]
    public async Task RowLevelSecurity_HocVienNgoaiLopBiTra403KhiLamBaiHoacXemDiem()
    {
        using var ctx = CreateContext();
        await SeedExamFixtureAsync(ctx);

        // Học sinh U000005 chưa tham gia lớp L000001 -> Mọi thao tác vào thi / làm bài / xem điểm đều trả 403
        var outsiderCtrl = CreateExamController(ctx);
        AttachUser(outsiderCtrl, "U000005", RoleCodes.RoleNameStudent);

        Assert.IsType<ForbidResult>(await outsiderCtrl.List("L000001"));
        Assert.IsType<ForbidResult>(await outsiderCtrl.PreExam("P000001"));
        Assert.IsType<ForbidResult>(await outsiderCtrl.KtMatKhau("P000001", "pass123"));
        Assert.IsType<ForbidResult>(await outsiderCtrl.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "pass123" }));
        Assert.IsType<ForbidResult>(await outsiderCtrl.WorkExam("P000001", 1));
        Assert.IsType<ForbidResult>(await outsiderCtrl.SetDapAnThi(new SaveAnswerInputVM { MaPhong = "P000001", LanThu = 1, Stt = 1, DapAn = "B" }));
        Assert.IsType<ForbidResult>(await outsiderCtrl.SetEndExam("P000001", 1));
        Assert.IsType<ForbidResult>(await outsiderCtrl.ViewExam("P000001", 1));

        // Chủ lớp (không phải học viên ghi danh) gọi SetWorkExam cũng bị trả 403
        var teacherCtrl = CreateExamController(ctx);
        AttachUser(teacherCtrl, "U000002", RoleCodes.RoleNameTeacher);
        Assert.IsType<ForbidResult>(await teacherCtrl.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "pass123" }));
    }

    [Fact]
    public async Task GiaoVienChuLop_TaoSuaDeCauHoiVaCamThiThanhCong()
    {
        using var ctx = CreateContext();
        await SeedExamFixtureAsync(ctx);

        var ownerCtrl = CreateExamController(ctx);
        AttachUser(ownerCtrl, "U000002", RoleCodes.RoleNameTeacher);

        // 1. Tạo phòng thi mới -> sinh P000002 và gửi ThongBao cho 2 học viên đã tham gia lớp
        var createRes = await ownerCtrl.CreateExam(new CreateExamInputVM
        {
            MaLop = "L000001",
            TenPhong = "Đề cuối khóa",
            NgayMo = DateTime.Now.AddMinutes(-5),
            NgayDong = DateTime.Now.AddDays(5),
            ThoiLuong = 45,
            LuotThi = 2,
            XemLai = true
        });
        Assert.IsType<JsonResult>(createRes);
        Assert.True(await ctx.PhongThis.AnyAsync(p => p.MaPhong == "P000002"));
        Assert.Equal(2, await ctx.ThongBaos.CountAsync(t => t.LoaiTb == "EXAM"));

        // 2. Thêm câu hỏi & sửa câu hỏi trong P000002
        var addQ = await ownerCtrl.CreateQuest(new SaveQuestionInputVM
        {
            MaPhong = "P000002",
            CauHoi = "Chọn 2 thành phần của RBAC?",
            OptionA = "Role",
            OptionB = "CSS",
            OptionC = "Permission",
            OptionD = "HTML",
            DapAn = "c, a",
            LoiGiai = "RBAC gồm Role và Permission."
        });
        Assert.IsType<JsonResult>(addQ);

        var savedQ = await ctx.CauHoiThis.FirstAsync(q => q.MaPhong == "P000002" && q.Stt == 1);
        Assert.Equal("A,C", savedQ.DapAn); // Đã chuẩn hóa

        var editQ = await ownerCtrl.EditQuest(new SaveQuestionInputVM
        {
            MaPhong = "P000002",
            Stt = 1,
            CauHoi = "Đâu là chuẩn đặt tên Permission?",
            OptionA = "tainguyen.hanhdong",
            OptionB = "admin_only",
            DapAn = "a",
            LoiGiai = "Chuẩn tainguyen.hanhdong."
        });
        Assert.IsType<JsonResult>(editQ);
        Assert.Equal("A", (await ctx.CauHoiThis.FirstAsync(q => q.MaPhong == "P000002" && q.Stt == 1)).DapAn);

        // 3. Cấm thi học viên U000003 rồi gỡ cấm
        await ownerCtrl.SetBanned(new ToggleBanInputVM { MaPhong = "P000001", MaNd = "U000003", LyDo = "Tra tài liệu" });
        Assert.True(await ctx.BiCamThis.AnyAsync(b => b.MaPhong == "P000001" && b.MaNd == "U000003"));

        await ownerCtrl.SetBanned(new ToggleBanInputVM { MaPhong = "P000001", MaNd = "U000003" });
        Assert.False(await ctx.BiCamThis.AnyAsync(b => b.MaPhong == "P000001" && b.MaNd == "U000003"));
    }

    [Fact]
    public async Task HocVienDaThamGia_LamBaiChamDiemTuDongVaChanXemDiemHocVienKhac()
    {
        using var ctx = CreateContext();
        await SeedExamFixtureAsync(ctx);

        var studentACtrl = CreateExamController(ctx);
        AttachUser(studentACtrl, "U000003", RoleCodes.RoleNameStudent);

        // 1. Sai mật khẩu -> BadRequest
        var wrongPw = await studentACtrl.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "sai" });
        Assert.IsType<BadRequestObjectResult>(wrongPw);

        // 2. Đúng mật khẩu -> Tạo lượt thi lần 1
        var startOk = await studentACtrl.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "pass123" });
        Assert.IsType<JsonResult>(startOk);
        Assert.True(await ctx.ThoiGianLamBais.AnyAsync(t => t.MaNd == "U000003" && t.MaPhong == "P000001" && t.LanThu == 1));

        // 3. Vào trang WorkExam -> Render View không lộ đáp án
        var workView = Assert.IsType<ViewResult>(await studentACtrl.WorkExam("P000001", 1));
        Assert.Equal("WorkExam", workView.ViewName);

        // 4. Lưu đáp án: Câu 1 chọn B (Đúng), Câu 2 chọn A (Sai) -> Nộp bài -> Điểm 5.0/10
        Assert.IsType<JsonResult>(await studentACtrl.SetDapAnThi(new SaveAnswerInputVM { MaPhong = "P000001", LanThu = 1, Stt = 1, DapAn = "B" }));
        Assert.IsType<JsonResult>(await studentACtrl.SetDapAnThi(new SaveAnswerInputVM { MaPhong = "P000001", LanThu = 1, Stt = 2, DapAn = "A" }));

        var endRes = Assert.IsType<JsonResult>(await studentACtrl.SetEndExam("P000001", 1));
        var attemptAfter = await ctx.ThoiGianLamBais.FirstAsync(t => t.MaNd == "U000003" && t.MaPhong == "P000001" && t.LanThu == 1);
        Assert.NotNull(attemptAfter.KetThuc);

        // 5. Xem kết quả của chính mình -> 5.0 / 10 (1 đúng, 1 sai)
        var viewOwn = Assert.IsType<ViewResult>(await studentACtrl.ViewExam("P000001", 1));
        var resultVm = Assert.IsType<ViewExamResultVM>(viewOwn.Model);
        Assert.Equal(5.0, resultVm.DiemSo);
        Assert.Equal(1, resultVm.SoCauDung);
        Assert.Equal(1, resultVm.SoCauSai);

        // 6. Hết lượt thi (LuotThi = 1) -> Không được bắt đầu lượt 2
        var exhausted = await studentACtrl.SetWorkExam(new StartExamInputVM { MaPhong = "P000001", MatKhau = "pass123" });
        Assert.IsType<BadRequestObjectResult>(exhausted);

        // 7. Học viên B (U000007, cùng lớp) cố xem điểm của Học viên A (U000003) -> Trả 403 ForbidResult!
        var studentBCtrl = CreateExamController(ctx);
        AttachUser(studentBCtrl, "U000007", RoleCodes.RoleNameStudent);
        Assert.IsType<ForbidResult>(await studentBCtrl.ViewExam("P000001", 1, studentId: "U000003"));

        // 8. Giáo viên chủ lớp U000002 xem điểm & bài làm của Học viên A -> Thành công!
        var ownerCtrl = CreateExamController(ctx);
        AttachUser(ownerCtrl, "U000002", RoleCodes.RoleNameTeacher, ajax: false);
        var teacherViewStudent = Assert.IsType<ViewResult>(await ownerCtrl.ViewExam("P000001", 1, studentId: "U000003"));
        Assert.Equal("ViewExam", teacherViewStudent.ViewName);

        var pointBoardView = Assert.IsType<ViewResult>(await ownerCtrl.GetPointExam("P000001"));
        Assert.Equal("PointBoard", pointBoardView.ViewName);
    }
}
