using System.Net;
using System.Text.RegularExpressions;
using DayHocTrucTuyen.Data;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DayHocTrucTuyen.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@integration.test";
    public const string TeacherEmail = "teacher@integration.test";
    public const string StudentEmail = "student@integration.test";
    public const string PendingStudentEmail = "pendingstudent@integration.test";
    public const string DefaultPassword = "123456";

    public static readonly DateTime SeededWithdrawTime = new(2026, 12, 10, 9, 30, 0, DateTimeKind.Unspecified);

    private readonly string _dbName = $"DayHocTrucTuyen_Integration_{Guid.NewGuid():N}";
    private int _seeded;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            // Gỡ bỏ toàn bộ đăng ký DbContext / SQL Server thật (bao gồm IDbContextOptionsConfiguration của EF Core 9)
            var dbDescriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<DayHocTrucTuyenContext>)
                    || d.ServiceType == typeof(DayHocTrucTuyenContext)
                    || d.ServiceType == typeof(DbContextOptions)
                    || d.ServiceType == typeof(IDbContextOptionsConfiguration<DayHocTrucTuyenContext>))
                .ToList();

            foreach (var descriptor in dbDescriptors)
            {
                services.Remove(descriptor);
            }

            // Thay thế bằng EF Core In-Memory Database độc lập cho mỗi Factory
            services.AddDbContext<DayHocTrucTuyenContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public async Task EnsureSeededAsync()
    {
        if (Interlocked.Exchange(ref _seeded, 1) == 1)
            return;

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();

        if (!await db.LoaiNds.AnyAsync())
        {
            db.LoaiNds.AddRange(
                new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
                new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
                new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
            );
            await db.SaveChangesAsync();
        }

        await DbInitializer.SeedRbacPermissionsAsync(db);

        if (!await db.GoiNangCaps.AnyAsync())
        {
            db.GoiNangCaps.AddRange(
                new GoiNangCap { MaGoi = "VIP", TenGoi = "Vip", GiaTien = 10_000m, HieuLuc = 1, MoTa = "Khung Vip.|Upload 50MB." },
                new GoiNangCap { MaGoi = "SVIP", TenGoi = "SVip", GiaTien = 30_000m, HieuLuc = 6, MoTa = "Khung SVip.|Upload 50MB." },
                new GoiNangCap { MaGoi = "PRE", TenGoi = "Premium", GiaTien = 50_000m, HieuLuc = 12, MoTa = "Khung Pre.|Upload 100MB." }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Tags.AnyAsync())
        {
            db.Tags.AddRange(
                new Tag { MaTag = "T01", TenTag = "Thiết kế web" },
                new Tag { MaTag = "T02", TenTag = "Lập trình .Net" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.NguoiDungs.AnyAsync())
        {
            var admin = new NguoiDung
            {
                MaNd = "U000001",
                MaLoai = RoleCodes.Admin,
                HoLot = "Dương Quốc",
                Ten = "Việt",
                Email = AdminEmail,
                Sdt = "0356568538",
                GioiTinh = "Nam",
                NgaySinh = new DateTime(2005, 11, 21),
                BiDanh = "U000001",
                TrangThai = true
            };
            admin.DatMatKhauMoi(DefaultPassword);

            var teacher = new NguoiDung
            {
                MaNd = "U000002",
                MaLoai = RoleCodes.GiaoVien,
                HoLot = "Lâm Linh",
                Ten = "Tuyết",
                Email = TeacherEmail,
                Sdt = "0912345002",
                GioiTinh = "Nữ",
                NgaySinh = new DateTime(2000, 5, 12),
                BiDanh = "linh-tuyet",
                TrangThai = true
            };
            teacher.DatMatKhauMoi(DefaultPassword);

            var student = new NguoiDung
            {
                MaNd = "U000003",
                MaLoai = RoleCodes.HocSinh,
                HoLot = "Ngô Minh",
                Ten = "Nguyệt",
                Email = StudentEmail,
                Sdt = "0912345003",
                GioiTinh = "Nữ",
                NgaySinh = new DateTime(2005, 8, 19),
                BiDanh = "minh-nguyet",
                TrangThai = true
            };
            student.DatMatKhauMoi(DefaultPassword);

            var pendingStudent = new NguoiDung
            {
                MaNd = "U000005",
                MaLoai = RoleCodes.HocSinh,
                HoLot = "Nguyễn Nhật",
                Ten = "Duy",
                Email = PendingStudentEmail,
                Sdt = "0912345005",
                GioiTinh = "Nam",
                NgaySinh = new DateTime(2005, 2, 10),
                BiDanh = "nhat-duy",
                TrangThai = true
            };
            pendingStudent.DatMatKhauMoi(DefaultPassword);

            db.NguoiDungs.AddRange(admin, teacher, student, pendingStudent);

            db.ViNguoiDungs.AddRange(
                new ViNguoiDung { MaNd = "U000001", SoDu = 200_000m, TrangThai = true },
                new ViNguoiDung { MaNd = "U000002", SoDu = 250_000m, TrangThai = true },
                new ViNguoiDung { MaNd = "U000003", SoDu = 100_000m, TrangThai = true },
                new ViNguoiDung { MaNd = "U000005", SoDu = 50_000m, TrangThai = true }
            );

            db.PheDuyets.Add(new PheDuyet
            {
                MaNd = "U000005",
                NgayDangKy = DateTime.Now.AddHours(-2),
                TrangThai = 0,
                GhiChu = "Xin đăng ký giảng dạy môn .NET."
            });

            db.LopHocs.Add(new LopHoc
            {
                MaLop = "L000001",
                MaNd = "U000002",
                TenLop = "Lập trình ASP.NET Core 9",
                BiDanh = "asp-net-9",
                GiaTien = 0m,
                MoTa = "Khóa học kiểm thử tích hợp.",
                TrangThai = true,
                NgayTao = DateTime.Now.AddDays(-3)
            });

            db.YeuCauThanhToans.Add(new YeuCauThanhToan
            {
                MaNd = "U000002",
                ThoiGian = SeededWithdrawTime,
                LoaiThanhToan = "MoMo",
                SoTaiKhoan = "0912345002",
                SoTien = 50_000m,
                TrangThai = 0,
                GhiChu = "Rút doanh thu kiểm thử"
            });

            db.BaoCaos.Add(new BaoCao
            {
                MaBaoCao = "BC000001",
                MaNd = "U000003",
                ThoiGian = DateTime.Now.AddHours(-1),
                ChiMuc = "/courses/room/detail/asp-net-9",
                NoiDung = "Báo cáo mẫu cho kiểm thử tích hợp.",
                GhiChu = "Cần kiểm tra nội dung."
            });

            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Tạo HttpClient đã đăng nhập thật qua POST /account/getLogin kèm Cookie Auth + AntiForgeryToken hợp lệ.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string email,
        string password = DefaultPassword,
        bool allowAutoRedirect = true)
    {
        await EnsureSeededAsync();

        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowAutoRedirect,
            HandleCookies = true
        });

        var token = await ExtractAntiforgeryTokenAsync(client, "/account/getLogin");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["MatKhau"] = password,
            ["RememberMe"] = "false",
            ["__RequestVerificationToken"] = token
        });

        using var loginResponse = await client.PostAsync("/account/getLogin", form);

        // Khi AllowAutoRedirect = false sẽ trả 302 Redirect về "/"; khi true sẽ theo tới 200 OK
        if (loginResponse.StatusCode != HttpStatusCode.Found && loginResponse.StatusCode != HttpStatusCode.OK)
        {
            var body = await loginResponse.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Đăng nhập test thất bại cho {email} (HTTP {(int)loginResponse.StatusCode}): {body}");
        }

        return client;
    }

    public static async Task<string> ExtractAntiforgeryTokenAsync(HttpClient client, string pageUrl)
    {
        var html = await client.GetStringAsync(pageUrl);
        var match = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            match = Regex.Match(
                html,
                @"value=""([^""]+)""[^>]*name=""__RequestVerificationToken""",
                RegexOptions.IgnoreCase);
        }

        if (!match.Success)
            throw new InvalidOperationException($"Không tìm thấy __RequestVerificationToken trên trang {pageUrl}.");

        return match.Groups[1].Value;
    }
}
