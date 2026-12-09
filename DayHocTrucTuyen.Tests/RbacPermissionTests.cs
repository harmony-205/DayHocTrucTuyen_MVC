using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Data;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace DayHocTrucTuyen.Tests;

public class RbacPermissionTests
{
    private static DayHocTrucTuyenContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"RbacTests_{Guid.NewGuid():N}")
            .Options;
        return new DayHocTrucTuyenContext(options);
    }

    private static async Task SeedRolesUsersAndPermissionsAsync(DayHocTrucTuyenContext context)
    {
        context.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );

        var admin = new NguoiDung
        {
            MaNd = "U000001",
            MaLoai = RoleCodes.Admin,
            HoLot = "Quản trị",
            Ten = "Viên",
            Email = "admin@rbac.test",
            TrangThai = true,
            NgayTao = DateTime.UtcNow
        };
        admin.DatMatKhauMoi("123456");

        var teacher = new NguoiDung
        {
            MaNd = "U000002",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Giáo",
            Ten = "Viên",
            Email = "teacher@rbac.test",
            TrangThai = true,
            NgayTao = DateTime.UtcNow
        };
        teacher.DatMatKhauMoi("123456");

        var student = new NguoiDung
        {
            MaNd = "U000003",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Học",
            Ten = "Sinh",
            Email = "student@rbac.test",
            TrangThai = true,
            NgayTao = DateTime.UtcNow
        };
        student.DatMatKhauMoi("123456");

        var lockedAdmin = new NguoiDung
        {
            MaNd = "U000099",
            MaLoai = RoleCodes.Admin,
            HoLot = "Bị",
            Ten = "Khóa",
            Email = "locked@rbac.test",
            TrangThai = false,
            NgayTao = DateTime.UtcNow
        };
        lockedAdmin.DatMatKhauMoi("123456");

        context.NguoiDungs.AddRange(admin, teacher, student, lockedAdmin);
        await context.SaveChangesAsync();

        await DbInitializer.SeedRbacPermissionsAsync(context);
    }

    private static ClaimsPrincipal CreatePrincipal(string maNd, string email, string roleClaim)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, maNd),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, roleClaim)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public void EfModel_PermissionVaVaiTroQuyen_DungKhoaChinhVaUniqueIndex()
    {
        using var context = CreateInMemoryContext();

        var permEntity = context.Model.FindEntityType(typeof(Permission))!;
        var codeIndex = permEntity.GetIndexes().FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(Permission.Code)));
        Assert.NotNull(codeIndex);
        Assert.True(codeIndex!.IsUnique);

        var vtqEntity = context.Model.FindEntityType(typeof(VaiTroQuyen))!;
        var pkProps = vtqEntity.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray();
        Assert.Equal(new[] { nameof(VaiTroQuyen.MaLoai), nameof(VaiTroQuyen.PermissionId) }, pkProps);
    }

    [Fact]
    public async Task SeedRbacPermissions_IdempotentVaSeedDungMaTranQuyen()
    {
        using var context = CreateInMemoryContext();
        await SeedRolesUsersAndPermissionsAsync(context);

        // Chạy lại lần 2 để đảm bảo không sinh bản ghi trùng
        await DbInitializer.SeedRbacPermissionsAsync(context);

        Assert.Equal(PermissionCodes.All.Count, await context.Permissions.CountAsync());
        Assert.All(await context.Permissions.ToListAsync(), p => Assert.Contains('.', p.Code));

        var adminCount = await context.VaiTroQuyens.CountAsync(x => x.MaLoai == RoleCodes.Admin);
        var teacherCount = await context.VaiTroQuyens.CountAsync(x => x.MaLoai == RoleCodes.GiaoVien);
        var studentCount = await context.VaiTroQuyens.CountAsync(x => x.MaLoai == RoleCodes.HocSinh);

        Assert.Equal(PermissionCodes.DefaultRolePermissions[RoleCodes.Admin].Length, adminCount);
        Assert.Equal(PermissionCodes.DefaultRolePermissions[RoleCodes.GiaoVien].Length, teacherCount);
        Assert.Equal(PermissionCodes.DefaultRolePermissions[RoleCodes.HocSinh].Length, studentCount);
    }

    [Fact]
    public async Task PermissionService_PhanQuyenChinhXacCho3VaiTroVaChanTaiKhoanBiKhoa()
    {
        using var context = CreateInMemoryContext();
        await SeedRolesUsersAndPermissionsAsync(context);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PermissionService(context, cache);

        // Admin có toàn quyền quản trị
        Assert.True(await service.UserHasPermissionAsync("U000001", PermissionCodes.UsersManage));
        Assert.True(await service.UserHasPermissionAsync("U000001", PermissionCodes.PaymentsApprove));
        Assert.True(await service.UserHasPermissionAsync("U000001", PermissionCodes.ReportsManage));
        Assert.True(await service.UserHasPermissionAsync("U000001", PermissionCodes.SystemConfig));

        // Giáo viên được tạo/sửa khóa học, quản lý thi & xem điểm nhưng không được quản lý user hay duyệt rút tiền
        Assert.True(await service.UserHasPermissionAsync("U000002", PermissionCodes.CoursesCreate));
        Assert.True(await service.UserHasPermissionAsync("U000002", PermissionCodes.CoursesEdit));
        Assert.True(await service.UserHasPermissionAsync("U000002", PermissionCodes.ExamsManage));
        Assert.True(await service.UserHasPermissionAsync("U000002", PermissionCodes.GradesView));
        Assert.False(await service.UserHasPermissionAsync("U000002", PermissionCodes.UsersManage));
        Assert.False(await service.UserHasPermissionAsync("U000002", PermissionCodes.PaymentsApprove));
        Assert.False(await service.UserHasPermissionAsync("U000002", PermissionCodes.ReportsManage));

        // Học sinh theo nguyên tắc Least Privilege: xem khóa học, thi, xem điểm của mình; không được tạo/sửa khóa học hay quản lý thi
        Assert.True(await service.UserHasPermissionAsync("U000003", PermissionCodes.CoursesView));
        Assert.True(await service.UserHasPermissionAsync("U000003", PermissionCodes.ExamsTake));
        Assert.True(await service.UserHasPermissionAsync("U000003", PermissionCodes.GradesView));
        Assert.False(await service.UserHasPermissionAsync("U000003", PermissionCodes.CoursesCreate));
        Assert.False(await service.UserHasPermissionAsync("U000003", PermissionCodes.CoursesEdit));
        Assert.False(await service.UserHasPermissionAsync("U000003", PermissionCodes.ExamsManage));
        Assert.False(await service.UserHasPermissionAsync("U000003", PermissionCodes.UsersManage));

        // Tài khoản Admin bị khóa (Trang_Thai = false) bị chặn mọi quyền
        Assert.False(await service.UserHasPermissionAsync("U000099", PermissionCodes.UsersManage));
        Assert.False(await service.UserHasPermissionAsync("U000099", PermissionCodes.GradesView));
    }

    [Fact]
    public async Task PermissionService_CacheVaLamMoiQuyenDongTrongCsdl()
    {
        using var context = CreateInMemoryContext();
        await SeedRolesUsersAndPermissionsAsync(context);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PermissionService(context, cache);

        // Nạp cache lần đầu cho Giáo viên
        Assert.False(await service.UserHasPermissionAsync("U000002", "certificates.issue"));

        // Admin thêm Permission mới trực tiếp trong DB và gán cho Giáo viên mà không sửa code
        var dynamicPerm = new Permission
        {
            Code = "certificates.issue",
            GroupName = "certificates",
            Description = "Cấp chứng chỉ hoàn thành khóa học"
        };
        context.Permissions.Add(dynamicPerm);
        await context.SaveChangesAsync();

        context.VaiTroQuyens.Add(new VaiTroQuyen
        {
            MaLoai = RoleCodes.GiaoVien,
            PermissionId = dynamicPerm.Id
        });
        await context.SaveChangesAsync();

        // Chưa xóa cache -> vẫn đang đọc kết quả cache cũ (chứng minh cache đang hoạt động)
        Assert.False(await service.UserHasPermissionAsync("U000002", "certificates.issue"));

        // Xóa cache vai trò Giáo viên -> nhận quyền mới ngay lập tức
        service.InvalidateRoleCache(RoleCodes.GiaoVien);
        Assert.True(await service.UserHasPermissionAsync("U000002", "certificates.issue"));
    }

    [Fact]
    public async Task PermissionService_DoiVaiTroNguoiDungVaInvalidateUserCache_CapNhatNgayLapTuc()
    {
        using var context = CreateInMemoryContext();
        await SeedRolesUsersAndPermissionsAsync(context);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PermissionService(context, cache);

        // Học sinh ban đầu không có quyền tạo lớp học
        Assert.False(await service.UserHasPermissionAsync("U000003", PermissionCodes.CoursesCreate));

        // Admin phê duyệt nâng Học sinh lên Giáo viên
        var student = await context.NguoiDungs.FirstAsync(u => u.MaNd == "U000003");
        student.MaLoai = RoleCodes.GiaoVien;
        await context.SaveChangesAsync();

        service.InvalidateUserCache("U000003");

        Assert.True(await service.UserHasPermissionAsync("U000003", PermissionCodes.CoursesCreate));
    }

    [Fact]
    public async Task AuthorizationPipeline_PermissionHandlerVaRolesAuthorizationHandler_TuongThichSongSong()
    {
        var dbName = $"RbacPipeline_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<DayHocTrucTuyenContext>(opt => opt.UseInMemoryDatabase(dbName));

        services.AddAuthorization(options =>
        {
            foreach (var perm in PermissionCodes.All)
            {
                options.AddPolicy(perm.Code, policy =>
                    policy.RequireAuthenticatedUser()
                          .AddRequirements(new PermissionRequirement(perm.Code)));
            }
        });
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthorizationHandler, RolesAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();

        using var provider = services.BuildServiceProvider();

        using (var seedScope = provider.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
            await SeedRolesUsersAndPermissionsAsync(db);
        }

        using var testScope = provider.CreateScope();
        var authService = testScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var policyProvider = testScope.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();

        var adminPrincipal = CreatePrincipal("U000001", "admin@rbac.test", RoleCodes.RoleNameAdmin);
        var teacherPrincipal = CreatePrincipal("U000002", "teacher@rbac.test", RoleCodes.RoleNameTeacher);
        var studentPrincipal = CreatePrincipal("U000003", "student@rbac.test", RoleCodes.RoleNameStudent);
        var lockedPrincipal = CreatePrincipal("U000099", "locked@rbac.test", RoleCodes.RoleNameAdmin);

        // 1. Kiểm tra Policy Permission tĩnh đã đăng ký trong Program.cs
        Assert.True((await authService.AuthorizeAsync(adminPrincipal, PermissionCodes.UsersManage)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(teacherPrincipal, PermissionCodes.UsersManage)).Succeeded);
        Assert.True((await authService.AuthorizeAsync(teacherPrincipal, PermissionCodes.CoursesCreate)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(studentPrincipal, PermissionCodes.CoursesCreate)).Succeeded);
        Assert.True((await authService.AuthorizeAsync(studentPrincipal, PermissionCodes.GradesView)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(lockedPrincipal, PermissionCodes.UsersManage)).Succeeded);

        // 2. Kiểm tra Policy động qua PermissionPolicyProvider ("permission:reports.manage" và quyền mới)
        var prefixedPolicy = await policyProvider.GetPolicyAsync("permission:reports.manage");
        Assert.NotNull(prefixedPolicy);
        Assert.True((await authService.AuthorizeAsync(adminPrincipal, null, prefixedPolicy!)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(studentPrincipal, null, prefixedPolicy!)).Succeeded);

        // 3. Kiểm tra RolesAuthorizationHandler cũ ([Authorize(Roles = "Admin")]) vẫn hoạt động song song
        var adminRoleReq = new RolesAuthorizationRequirement(new[] { "Admin" });
        Assert.True((await authService.AuthorizeAsync(adminPrincipal, null, adminRoleReq)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(teacherPrincipal, null, adminRoleReq)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(lockedPrincipal, null, adminRoleReq)).Succeeded);
    }
}
