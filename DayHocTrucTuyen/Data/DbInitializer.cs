using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(DayHocTrucTuyenContext context)
    {
        if (context.Database.IsNpgsql())
        {
            await context.Database.EnsureCreatedAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
        }

        // 1. Seed LoaiND (3 vai trò: Quản trị viên, Giáo viên, Học sinh)
        if (!await context.LoaiNds.AnyAsync())
        {
            context.LoaiNds.AddRange(
                new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
                new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
                new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
            );
            await context.SaveChangesAsync();
        }

        // 1b. Seed Permission & VaiTroQuyen (RBAC động — idempotent, tự bổ sung các quyền còn thiếu)
        await SeedRbacPermissionsAsync(context);

        // 2. Seed GoiNangCap (3 gói đặc quyền chuẩn theo Prototype Màn 11)
        if (!await context.GoiNangCaps.AnyAsync())
        {
            context.GoiNangCaps.AddRange(
                new GoiNangCap
                {
                    MaGoi = "VIP",
                    TenGoi = "Vip",
                    GiaTien = 10_000m,
                    HieuLuc = 1,
                    MoTa = "Khung dành riêng cho Vip.|Không giới hạn sử dụng tính năng.|Sử dụng biểu tượng cảm xúc đặc biệt.|Giới hạn upload file 50MB.|Hỗ trợ trực tiếp 24/7."
                },
                new GoiNangCap
                {
                    MaGoi = "SVIP",
                    TenGoi = "SVip",
                    GiaTien = 30_000m,
                    HieuLuc = 6,
                    MoTa = "Khung dành riêng cho SVip.|Không giới hạn sử dụng tính năng.|Sử dụng biểu tượng cảm xúc đặc biệt.|Giới hạn upload file 50MB.|Hỗ trợ trực tiếp 24/7."
                },
                new GoiNangCap
                {
                    MaGoi = "PRE",
                    TenGoi = "Premium",
                    GiaTien = 50_000m,
                    HieuLuc = 12,
                    MoTa = "Khung dành riêng cho Pre.|Không giới hạn sử dụng tính năng.|Sử dụng biểu tượng cảm xúc đặc biệt.|Giới hạn upload file 100MB.|Hỗ trợ trực tiếp 24/7."
                }
            );
            await context.SaveChangesAsync();
        }

        // 3. Seed Tag (14 thẻ chủ đề theo Prototype Màn 4, 6, 18)
        if (!await context.Tags.AnyAsync())
        {
            context.Tags.AddRange(
                new Tag { MaTag = "T01", TenTag = "Thiết kế web" },
                new Tag { MaTag = "T02", TenTag = "Lập trình .Net" },
                new Tag { MaTag = "T03", TenTag = "Cơ sở dữ liệu" },
                new Tag { MaTag = "T04", TenTag = "Quản trị hệ thống" },
                new Tag { MaTag = "T05", TenTag = "Lý thuyết đồ thị" },
                new Tag { MaTag = "T06", TenTag = "HTML" },
                new Tag { MaTag = "T07", TenTag = "CSS" },
                new Tag { MaTag = "T08", TenTag = "Java Script" },
                new Tag { MaTag = "T09", TenTag = "Bảo mật" },
                new Tag { MaTag = "T10", TenTag = "Trí tuệ nhân tạo" },
                new Tag { MaTag = "T11", TenTag = "PHP" },
                new Tag { MaTag = "T12", TenTag = "Python" },
                new Tag { MaTag = "T13", TenTag = "Tiếng Anh" },
                new Tag { MaTag = "T14", TenTag = "Ngữ Văn" },
                new Tag { MaTag = "T15", TenTag = "Hóa Học" },
                new Tag { MaTag = "T16", TenTag = "Sinh Học" }
            );
            await context.SaveChangesAsync();
        }

        // 4. Seed NguoiDung + ViNguoiDung (11 thành viên khớp Prototype Màn 4 & Màn 9; mật khẩu mặc định: 123456)
        if (!await context.NguoiDungs.AnyAsync())
        {
            var baseDate = new DateTime(2026, 3, 27, 17, 54, 25);

            var users = new List<NguoiDung>
            {
                new() { MaNd = "U000001", MaLoai = RoleCodes.Admin, HoLot = "Dương Quốc", Ten = "Việt", Email = "duongvietkp2005@gmail.com", Sdt = "0356568538", GioiTinh = "Nam", NgaySinh = new DateTime(2005, 11, 21), BiDanh = "U000001", MoTa = "Xin chào, mình tên là Dương Quốc Việt !", NgayTao = baseDate, TrangThai = true },
                new() { MaNd = "U000002", MaLoai = RoleCodes.GiaoVien, HoLot = "Lâm Linh", Ten = "Tuyết", Email = "linhtuyet@gmail.com", Sdt = "0912345002", GioiTinh = "Nữ", NgaySinh = new DateTime(2000, 5, 12), BiDanh = "linh-tuyet", MoTa = "Giảng viên Trí tuệ nhân tạo & Python.", NgayTao = baseDate.AddDays(1), TrangThai = true },
                new() { MaNd = "U000003", MaLoai = RoleCodes.HocSinh, HoLot = "Ngô Minh", Ten = "Nguyệt", Email = "minhnguyet@gmail.com", Sdt = "0912345003", GioiTinh = "Nữ", NgaySinh = new DateTime(2005, 8, 19), NgayTao = baseDate.AddDays(2), TrangThai = true },
                new() { MaNd = "U000004", MaLoai = RoleCodes.GiaoVien, HoLot = "Lâm Thu", Ten = "Hà", Email = "thuha@gmail.com", Sdt = "0912345004", GioiTinh = "Nữ", NgaySinh = new DateTime(1999, 3, 15), BiDanh = "thu-ha", MoTa = "Giảng viên Lập trình Web & Ngoại ngữ.", NgayTao = baseDate.AddDays(3), TrangThai = true },
                new() { MaNd = "U000005", MaLoai = RoleCodes.HocSinh, HoLot = "Nguyễn Nhật", Ten = "Duy", Email = "nhatduy@gmail.com", Sdt = "0912345005", GioiTinh = "Nam", NgaySinh = new DateTime(2005, 2, 10), NgayTao = baseDate.AddDays(4), TrangThai = true },
                new() { MaNd = "U000006", MaLoai = RoleCodes.GiaoVien, HoLot = "Hồ Ánh", Ten = "Nguyệt", Email = "anhnguyet@gmail.com", Sdt = "0912345006", GioiTinh = "Nữ", NgaySinh = new DateTime(2001, 7, 22), BiDanh = "anh-nguyet", MoTa = "Giảng viên .NET & Kiến trúc Web.", NgayTao = baseDate.AddDays(5), TrangThai = true },
                new() { MaNd = "U000007", MaLoai = RoleCodes.HocSinh, HoLot = "Trần Hoàng", Ten = "Nam", Email = "hoangnam@gmail.com", Sdt = "0912345007", GioiTinh = "Nam", NgayTao = baseDate.AddDays(6), TrangThai = true },
                new() { MaNd = "U000008", MaLoai = RoleCodes.HocSinh, HoLot = "Lê Quốc", Ten = "Thắng", Email = "quocthang@gmail.com", Sdt = "0912345008", GioiTinh = "Nam", NgayTao = baseDate.AddDays(7), TrangThai = true },
                new() { MaNd = "U000009", MaLoai = RoleCodes.HocSinh, HoLot = "Nguyễn Hải", Ten = "Dương", Email = "haiduong@gmail.com", Sdt = "0912345009", GioiTinh = "Nam", NgayTao = baseDate.AddDays(8), TrangThai = true },
                new() { MaNd = "U000010", MaLoai = RoleCodes.HocSinh, HoLot = "Lê Mộng", Ten = "Tuyền", Email = "mongtuyen@gmail.com", Sdt = "0912345010", GioiTinh = "Nữ", NgayTao = baseDate.AddDays(9), TrangThai = true },
                new() { MaNd = "U000011", MaLoai = RoleCodes.HocSinh, HoLot = "Hồ Tấn", Ten = "Tài", Email = "tantai@gmail.com", Sdt = "0912345011", GioiTinh = "Nam", NgayTao = baseDate.AddDays(10), TrangThai = true }
            };

            foreach (var u in users)
            {
                u.DatMatKhauMoi("123456");
            }

            context.NguoiDungs.AddRange(users);

            foreach (var u in users)
            {
                context.ViNguoiDungs.Add(new ViNguoiDung
                {
                    MaNd = u.MaNd,
                    SoDu = u.MaNd == "U000001" ? 109_191m : 150_000m,
                    NgayMo = u.NgayTao,
                    TrangThai = true
                });
            }

            // Gói nâng cấp mẫu cho Admin U000001
            context.TrangThaiNangCaps.Add(new TrangThaiNangCap
            {
                MaNd = "U000001",
                MaGoi = "PRE",
                NgayDangKy = new DateTime(2026, 11, 25, 8, 28, 0)
            });

            // Lịch sử giao dịch mẫu khớp Màn 10
            context.LichSuGiaoDichs.AddRange(
                new LichSuGiaoDich { MaNd = "U000001", ThoiGian = new DateTime(2026, 11, 19, 2, 3, 0), ThuVao = true, SoTien = 109_191m, SoDu = 109_191m, GhiChu = "Nhận tiền từ quà tặng." },
                new LichSuGiaoDich { MaNd = "U000001", ThoiGian = new DateTime(2026, 11, 24, 10, 22, 0), ThuVao = false, SoTien = 60_000m, SoDu = 49_191m, GhiChu = "Phí tham gia lớp: Lập Trình Web" },
                new LichSuGiaoDich { MaNd = "U000001", ThoiGian = new DateTime(2026, 11, 25, 8, 27, 0), ThuVao = true, SoTien = 100_000m, SoDu = 149_191m, GhiChu = "Nạp 100,000 VNĐ vào tài khoản." },
                new LichSuGiaoDich { MaNd = "U000001", ThoiGian = new DateTime(2026, 11, 25, 8, 28, 0), ThuVao = false, SoTien = 50_000m, SoDu = 99_191m, GhiChu = "Nâng cấp tài khoản với gói: Premium" },
                new LichSuGiaoDich { MaNd = "U000001", ThoiGian = new DateTime(2026, 11, 25, 8, 42, 0), ThuVao = true, SoTien = 10_000m, SoDu = 109_191m, GhiChu = "Nạp 10,000 VNĐ vào tài khoản." }
            );

            await context.SaveChangesAsync();
        }

        // 5. Seed LopHoc, LopThuocTag, HocSinhThuocLop, BaiDang, PhongThi & ThongBao mẫu
        if (!await context.LopHocs.AnyAsync())
        {
            var courses = new List<LopHoc>
            {
                new() { MaLop = "L000001", MaNd = "U000004", TenLop = "PHP căn bản", BiDanh = "php-can-ban", GiaTien = 0m, MoTa = "Hướng dẫn lập trình web nền tảng với ngôn ngữ PHP và MySQL.", NgayTao = new DateTime(2026, 4, 10), TrangThai = true },
                new() { MaLop = "L000002", MaNd = "U000006", TenLop = "Lập Trình Web", BiDanh = "lap-trinh-web", GiaTien = 60_000m, MoTa = "Dành cho những ai có yêu thích lập trình web hiện đại với ASP.NET Core MVC.", NgayTao = new DateTime(2026, 4, 20), TrangThai = true },
                new() { MaLop = "L000003", MaNd = "U000006", TenLop = "Lập Trình Web Nâng Cao", BiDanh = "web-nang-cao", GiaTien = 120_000m, MoTa = "Dạy kỹ thuật nâng cao cho những bạn yêu thích mảng lập trình web.", NgayTao = new DateTime(2026, 5, 15), TrangThai = true },
                new() { MaLop = "L000004", MaNd = "U000001", TenLop = "Tiếng Anh căn bản", BiDanh = "tieng-anh-cb", GiaTien = 0m, MoTa = "Đào tạo tiếng Anh cho các bạn mất gốc, đảm bảo chất lượng IELTS trên 6.5.", NgayTao = new DateTime(2026, 11, 11), TrangThai = true },
                new() { MaLop = "L000005", MaNd = "U000001", TenLop = "Ngữ văn 12", BiDanh = "ngu-van-12", GiaTien = 0m, MoTa = "Sự giàu đẹp của thơ ca, văn học Việt Nam trong chương trình giảng dạy lớp 12.", NgayTao = new DateTime(2026, 11, 11), TrangThai = true },
                new() { MaLop = "L000006", MaNd = "U000002", TenLop = "AI và bạn", BiDanh = "ets-mcd-epp", GiaTien = 0m, MoTa = "Hướng dẫn tạo AI trò chuyện với Python.", NgayTao = new DateTime(2026, 11, 15), TrangThai = true }
            };
            context.LopHocs.AddRange(courses);
            await context.SaveChangesAsync();

            context.LopThuocTags.AddRange(
                new LopThuocTag { MaLop = "L000001", MaTag = "T01" },
                new LopThuocTag { MaLop = "L000001", MaTag = "T11" },
                new LopThuocTag { MaLop = "L000002", MaTag = "T01" },
                new LopThuocTag { MaLop = "L000002", MaTag = "T02" },
                new LopThuocTag { MaLop = "L000003", MaTag = "T01" },
                new LopThuocTag { MaLop = "L000003", MaTag = "T02" },
                new LopThuocTag { MaLop = "L000004", MaTag = "T13" },
                new LopThuocTag { MaLop = "L000005", MaTag = "T14" },
                new LopThuocTag { MaLop = "L000006", MaTag = "T10" },
                new LopThuocTag { MaLop = "L000006", MaTag = "T12" }
            );

            context.HocSinhThuocLops.AddRange(
                new HocSinhThuocLop { MaNd = "U000003", MaLop = "L000001", NgayThamGia = new DateTime(2026, 5, 1) },
                new HocSinhThuocLop { MaNd = "U000003", MaLop = "L000002", NgayThamGia = new DateTime(2026, 5, 2) },
                new HocSinhThuocLop { MaNd = "U000005", MaLop = "L000002", NgayThamGia = new DateTime(2026, 5, 3) },
                new HocSinhThuocLop { MaNd = "U000001", MaLop = "L000002", NgayThamGia = new DateTime(2026, 11, 24, 10, 22, 0) },
                new HocSinhThuocLop { MaNd = "U000001", MaLop = "L000003", NgayThamGia = new DateTime(2026, 11, 25, 9, 0, 0) }
            );

            var samplePost = new BaiDang
            {
                MaBai = "B000001",
                MaLop = "L000003",
                MaNd = "U000006",
                ThoiGian = DateTime.Now.AddDays(-5),
                NoiDung = "Chào mừng các bạn đến với lớp Lập Trình Web Nâng Cao! Hãy tải giáo trình buổi 1 và chuẩn bị cho bài kiểm tra đầu khóa nhé.",
                TrangThai = true
            };
            context.BaiDangs.Add(samplePost);
            context.Ghims.Add(new Ghim { MaBai = "B000001", ThoiGian = DateTime.Now.AddDays(-5) });

            var sampleExam = new PhongThi
            {
                MaPhong = "P000001",
                MaLop = "L000003",
                TenPhong = "Kiểm tra đánh giá đầu khóa ASP.NET Core",
                NgayTao = DateTime.Now.AddDays(-5),
                NgayMo = DateTime.Now.AddDays(-5),
                NgayDong = DateTime.Now.AddMonths(3),
                LuotThi = 3,
                XemLai = true,
                ThoiLuong = 30
            };
            context.PhongThis.Add(sampleExam);

            context.CauHoiThis.AddRange(
                new CauHoiThi
                {
                    Stt = 1,
                    MaPhong = "P000001",
                    CauHoi = "Trong ASP.NET Core MVC, phương thức nào trong DbContext được dùng để cấu hình khóa chính kép bằng Fluent API?\nA. OnConfiguring\nB. OnModelCreating\nC. SaveChangesAsync\nD. EnsureCreated",
                    DapAn = "B",
                    LoiGiai = "OnModelCreating(ModelBuilder) dùng entity.HasKey(e => new { ... }) để khai báo Composite Primary Key."
                },
                new CauHoiThi
                {
                    Stt = 2,
                    MaPhong = "P000001",
                    CauHoi = "Công nghệ nào trong hệ sinh thái ASP.NET Core hỗ trợ kết nối WebSocket thời gian thực cho chức năng Chat?\nA. Entity Framework Core\nB. Razor Pages\nC. SignalR\nD. AutoMapper",
                    DapAn = "C",
                    LoiGiai = "ASP.NET Core SignalR quản lý kết nối hai chiều real-time ưu tiên WebSocket."
                }
            );

            context.ThongBaos.AddRange(
                new ThongBao
                {
                    MaTb = "TB00001",
                    MaNd = "U000001",
                    ThoiGian = DateTime.Now.AddDays(-5),
                    LoaiTb = "EXAM",
                    TieuDe = "Bài thi mới",
                    NoiDung = "Từ lớp: Lập Trình Web Nâng Cao",
                    TrangThai = false,
                    LienKet = "/courses/room/detail/web-nang-cao"
                },
                new ThongBao
                {
                    MaTb = "TB00002",
                    MaNd = "U000001",
                    ThoiGian = DateTime.Now.AddDays(-5).AddMinutes(-10),
                    LoaiTb = "POST",
                    TieuDe = "Bài đăng mới",
                    NoiDung = "Từ lớp: Lập Trình Web Nâng Cao",
                    TrangThai = false,
                    LienKet = "/courses/room/detail/web-nang-cao"
                }
            );

            await context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Khởi tạo danh mục Permission chuẩn "tainguyen.hanhdong" và ánh xạ mặc định trong bảng VaiTroQuyen.
    /// Chạy idempotent để tự đồng bộ cho cả CSDL tạo mới lẫn CSDL đang hoạt động.
    /// </summary>
    public static async Task SeedRbacPermissionsAsync(DayHocTrucTuyenContext context)
    {
        var existingCodes = await context.Permissions
            .AsNoTracking()
            .Select(p => p.Code)
            .ToListAsync();
        var existingCodeSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);

        var newPermissions = PermissionCodes.All
            .Where(def => !existingCodeSet.Contains(def.Code))
            .Select(def => new Permission
            {
                Code = def.Code,
                GroupName = def.GroupName,
                Description = def.Description
            })
            .ToList();

        if (newPermissions.Count > 0)
        {
            context.Permissions.AddRange(newPermissions);
            await context.SaveChangesAsync();
        }

        var permissionIdByCode = await context.Permissions
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase);

        var existingRoleCodes = await context.LoaiNds
            .AsNoTracking()
            .Select(r => r.MaLoai)
            .ToListAsync();
        var existingRoleSet = new HashSet<string>(existingRoleCodes, StringComparer.OrdinalIgnoreCase);

        var existingMappings = await context.VaiTroQuyens
            .AsNoTracking()
            .Select(vq => new { vq.MaLoai, vq.PermissionId })
            .ToListAsync();
        var mappingSet = new HashSet<(string MaLoai, int PermissionId)>(
            existingMappings.Select(m => (m.MaLoai, m.PermissionId)));

        var newMappings = new List<VaiTroQuyen>();
        foreach (var (maLoai, permCodes) in PermissionCodes.DefaultRolePermissions)
        {
            if (!existingRoleSet.Contains(maLoai))
                continue;

            foreach (var code in permCodes)
            {
                if (!permissionIdByCode.TryGetValue(code, out var permId))
                    continue;

                if (mappingSet.Add((maLoai, permId)))
                {
                    newMappings.Add(new VaiTroQuyen
                    {
                        MaLoai = maLoai,
                        PermissionId = permId
                    });
                }
            }
        }

        if (newMappings.Count > 0)
        {
            context.VaiTroQuyens.AddRange(newMappings);
            await context.SaveChangesAsync();
        }
    }
}
