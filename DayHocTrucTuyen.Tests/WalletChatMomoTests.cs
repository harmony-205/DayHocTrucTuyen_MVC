using System.Security.Claims;
using DayHocTrucTuyen.Areas.Payment.Controllers;
using DayHocTrucTuyen.Areas.User.Controllers;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using DayHocTrucTuyen.Services;
using DayHocTrucTuyen.ViewModels.Payment;
using DayHocTrucTuyen.ViewModels.User;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace DayHocTrucTuyen.Tests;

public class WalletChatMomoTests
{
    private sealed class FakeEnv : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "DayHocTrucTuyen";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; }
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public FakeEnv(string envName = "Development") => EnvironmentName = envName;
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object> _store = new();
        public IDictionary<string, object> LoadTempData(HttpContext context) => _store;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static IConfiguration CreateMomoConfig(bool placeholderKeys = true) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["MomoAPI:MomoApiUrl"] = "https://test-payment.momo.vn/v2/gateway/api/create",
            ["MomoAPI:PartnerCode"] = placeholderKeys ? "MOMO_SANDBOX_PARTNER_CODE" : "MOMO_REAL_PARTNER",
            ["MomoAPI:AccessKey"] = placeholderKeys ? "MOMO_SANDBOX_ACCESS_KEY" : "REAL_ACCESS_KEY_123",
            ["MomoAPI:SecretKey"] = placeholderKeys ? "MOMO_SANDBOX_SECRET_KEY" : "REAL_SECRET_KEY_456",
            ["MomoAPI:ReturnUrl"] = "https://localhost:7150/payment/momo/ReturnUrl",
            ["MomoAPI:NotifyUrl"] = "https://localhost:7150/payment/momo/SavePay",
            ["MomoAPI:RequestType"] = "captureWallet"
        }).Build();

    private static DayHocTrucTuyenContext CreateSeededDb()
    {
        var ctx = new DayHocTrucTuyenContext(new DbContextOptionsBuilder<DayHocTrucTuyenContext>()
            .UseInMemoryDatabase($"WalletMomo_{Guid.NewGuid():N}")
            .Options);

        ctx.LoaiNds.AddRange(
            new LoaiNd { MaLoai = RoleCodes.Admin, TenLoai = "Quản trị viên" },
            new LoaiNd { MaLoai = RoleCodes.GiaoVien, TenLoai = "Giáo viên" },
            new LoaiNd { MaLoai = RoleCodes.HocSinh, TenLoai = "Học sinh" }
        );

        ctx.GoiNangCaps.AddRange(
            new GoiNangCap { MaGoi = "VIP", TenGoi = "Vip", GiaTien = 10_000m, HieuLuc = 1, MoTa = "Khung Vip." },
            new GoiNangCap { MaGoi = "SVIP", TenGoi = "SVip", GiaTien = 30_000m, HieuLuc = 6, MoTa = "Khung SVip." },
            new GoiNangCap { MaGoi = "PRE", TenGoi = "Premium", GiaTien = 50_000m, HieuLuc = 12, MoTa = "Khung Pre." }
        );

        var teacher = new NguoiDung
        {
            MaNd = "U000002",
            MaLoai = RoleCodes.GiaoVien,
            HoLot = "Lâm Linh",
            Ten = "Tuyết",
            Email = "gv@test.com",
            TrangThai = true
        };
        teacher.DatMatKhauMoi("123456");

        var student = new NguoiDung
        {
            MaNd = "U000003",
            MaLoai = RoleCodes.HocSinh,
            HoLot = "Ngô Minh",
            Ten = "Nguyệt",
            Email = "hs@test.com",
            TrangThai = true
        };
        student.DatMatKhauMoi("123456");

        ctx.NguoiDungs.AddRange(teacher, student);
        ctx.ViNguoiDungs.AddRange(
            new ViNguoiDung { MaNd = "U000002", SoDu = 200_000m, TrangThai = true },
            new ViNguoiDung { MaNd = "U000003", SoDu = 50_000m, TrangThai = true }
        );

        ctx.SaveChanges();
        return ctx;
    }

    private static HttpContext CreateHttpContext(string maNd, string roleName)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, maNd),
            new Claim(ClaimTypes.Role, roleName)
        };
        return new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"))
        };
    }

    // ==================== 1. UNIT TEST RÚT TIỀN (ViController) ====================

    [Fact]
    public async Task YcRutTien_GiaoVienDuSoDu_TamTruNgayVaChongRutTrungVuotSoDu()
    {
        using var ctx = CreateSeededDb();
        var controller = new ViController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000002", RoleCodes.RoleNameTeacher) }
        };

        // Lần 1: Rút 120,000 / 200,000 -> thành công, số dư tạm trừ ngay còn 80,000
        var first = await controller.YcRutTien(new WithdrawRequestVM
        {
            LoaiThanhToan = "MoMo",
            SoTaiKhoan = "0912345002",
            SoTien = 120_000m,
            GhiChu = "Rút doanh thu tháng 12"
        });
        Assert.IsType<JsonResult>(first);

        var vi = await ctx.ViNguoiDungs.FindAsync("U000002");
        Assert.Equal(80_000m, vi!.SoDu);

        var req = await ctx.YeuCauThanhToans.SingleAsync(y => y.MaNd == "U000002");
        Assert.Equal(0, req.TrangThai); // Đang chờ Admin duyệt
        Assert.Equal(120_000m, req.SoTien);
        Assert.Equal("MoMo", req.LoaiThanhToan);

        var tx = await ctx.LichSuGiaoDichs.SingleAsync(l => l.MaNd == "U000002");
        Assert.False(tx.ThuVao);
        Assert.Equal(120_000m, tx.SoTien);
        Assert.Equal(80_000m, tx.SoDu);
        Assert.Contains("MoMo", tx.GhiChu);

        Assert.Equal(1, await ctx.ThongBaos.CountAsync(t => t.MaNd == "U000002" && t.LoaiTb == "WITHDRAW"));

        // Lần 2: Cố rút tiếp 100,000 khi số dư chỉ còn 80,000 -> bị chặn BadRequest
        var second = await controller.YcRutTien(new WithdrawRequestVM
        {
            LoaiThanhToan = "MoMo",
            SoTaiKhoan = "0912345002",
            SoTien = 100_000m
        });
        Assert.IsType<BadRequestObjectResult>(second);
        Assert.Equal(80_000m, (await ctx.ViNguoiDungs.FindAsync("U000002"))!.SoDu);
        Assert.Equal(1, await ctx.YeuCauThanhToans.CountAsync(y => y.MaNd == "U000002"));
    }

    [Fact]
    public async Task YcRutTien_HocSinhGoiTrucTiep_BiChanForbidVaKhongTruTien()
    {
        using var ctx = CreateSeededDb();
        var controller = new ViController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000003", RoleCodes.RoleNameStudent) }
        };

        var result = await controller.YcRutTien(new WithdrawRequestVM
        {
            LoaiThanhToan = "MoMo",
            SoTaiKhoan = "0912345003",
            SoTien = 20_000m
        });

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(50_000m, (await ctx.ViNguoiDungs.FindAsync("U000003"))!.SoDu);
        Assert.Equal(0, await ctx.YeuCauThanhToans.CountAsync());
    }

    [Fact]
    public async Task YcRutTien_ViBiKhoa_BiChanBadRequest()
    {
        using var ctx = CreateSeededDb();
        var vi = await ctx.ViNguoiDungs.FindAsync("U000002");
        vi!.TrangThai = false;
        await ctx.SaveChangesAsync();

        var controller = new ViController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000002", RoleCodes.RoleNameTeacher) }
        };

        var res = await controller.YcRutTien(new WithdrawRequestVM
        {
            LoaiThanhToan = "Ngân hàng",
            SoTaiKhoan = "1234567890",
            SoTien = 50_000m
        });

        Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal(200_000m, (await ctx.ViNguoiDungs.FindAsync("U000002"))!.SoDu);
    }

    // ==================== 2. UNIT TEST MOMO HMAC-SHA256, DEV FALLBACK & IPN SAVEPAY ====================

    [Fact]
    public void MomoPaymentService_VerifyIpnSignature_HopLeVaChongGiaMaoDuLieu()
    {
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: false), new FakeHttpClientFactory(), new FakeEnv("Production"));

        var payload = new MomoIpnPayload
        {
            PartnerCode = "MOMO_REAL_PARTNER",
            OrderId = "DEP_U000003_20261210_abc123",
            RequestId = "req-123",
            Amount = 50_000,
            OrderInfo = "Nap vi",
            OrderType = "momo_wallet",
            TransId = 987654321,
            ResultCode = 0,
            Message = "Success",
            PayType = "qr",
            ResponseTime = 1765350000000,
            ExtraData = service.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" })
        };
        payload.Signature = service.BuildIpnSignature(payload);

        Assert.True(service.VerifyIpnSignature(payload));

        // Giả mạo tăng số tiền lên 5,000,000 mà giữ nguyên chữ ký -> phải bị từ chối!
        payload.Amount = 5_000_000;
        Assert.False(service.VerifyIpnSignature(payload));
    }

    [Fact]
    public async Task MomoController_PayPost_DevelopmentFallback_TraVeDevSandboxKemChuKyHopLe()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Development");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var httpCtx = CreateHttpContext("U000003", RoleCodes.RoleNameStudent);

        var controller = new MomoController(ctx, service, env)
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx },
            TempData = new TempDataDictionary(httpCtx, new FakeTempDataProvider())
        };

        var result = await controller.PayPost(100_000) as ViewResult;
        Assert.NotNull(result);
        Assert.Equal("DevSandbox", result!.ViewName);
        var vm = Assert.IsType<MomoDevSandboxVM>(result.Model);
        Assert.Equal(100_000, vm.Amount);
        Assert.False(string.IsNullOrWhiteSpace(vm.CreateSignature));
        Assert.Contains("signature", vm.IpnPayloadJson);
    }

    [Fact]
    public async Task MomoController_PayPost_ProductionChuaCauHinhKhoa_KhongChoPhepDevFallback()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Production");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var httpCtx = CreateHttpContext("U000003", RoleCodes.RoleNameStudent);

        var controller = new MomoController(ctx, service, env)
        {
            ControllerContext = new ControllerContext { HttpContext = httpCtx },
            TempData = new TempDataDictionary(httpCtx, new FakeTempDataProvider())
        };

        var result = await controller.PayPost(100_000);
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/user/manage/Index", redirect.Url);
    }

    [Fact]
    public async Task SavePay_ChuKySai_TuChoi400VaKhongCongTien()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Development");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var controller = new MomoController(ctx, service, env);

        var forgedPayload = new MomoIpnPayload
        {
            PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
            OrderId = "DEP_U000003_FORGED",
            RequestId = "req-forged",
            Amount = 1_000_000,
            OrderInfo = "Nap tien gia mao",
            ResultCode = 0,
            ExtraData = service.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" }),
            Signature = "0000000000000000000000000000000000000000000000000000000000000000"
        };

        var res = await controller.SavePay(forgedPayload);
        Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal(50_000m, (await ctx.ViNguoiDungs.FindAsync("U000003"))!.SoDu);
        Assert.Equal(0, await ctx.LichSuGiaoDichs.CountAsync());
    }

    [Fact]
    public async Task SavePay_NapViHopLe_CongTienGhiLichSuVaIdempotentKhiGoiLai()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Development");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var controller = new MomoController(ctx, service, env);

        var ipn = new MomoIpnPayload
        {
            PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
            OrderId = "DEP_U000003_20261210_001",
            RequestId = "req-001",
            Amount = 100_000,
            OrderInfo = "Nạp 100.000 VNĐ",
            TransId = 111222333,
            ResultCode = 0,
            Message = "Thành công",
            ResponseTime = 1765350000000,
            ExtraData = service.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" })
        };
        ipn.Signature = service.BuildIpnSignature(ipn);

        // Lần 1: Cộng tiền 50,000 + 100,000 = 150,000
        var first = await controller.SavePay(ipn);
        Assert.IsType<OkObjectResult>(first);
        Assert.Equal(150_000m, (await ctx.ViNguoiDungs.FindAsync("U000003"))!.SoDu);
        Assert.Equal(1, await ctx.LichSuGiaoDichs.CountAsync(x => x.MaNd == "U000003"));
        Assert.Equal(1, await ctx.ThongBaos.CountAsync(x => x.MaNd == "U000003" && x.LoaiTb == "DEPOSIT"));

        // Lần 2 (MoMo retry cùng OrderId): Idempotent, không cộng trùng tiền!
        var retry = await controller.SavePay(ipn);
        Assert.IsType<OkObjectResult>(retry);
        Assert.Equal(150_000m, (await ctx.ViNguoiDungs.FindAsync("U000003"))!.SoDu);
        Assert.Equal(1, await ctx.LichSuGiaoDichs.CountAsync(x => x.MaNd == "U000003"));
    }

    [Fact]
    public async Task SavePay_MuaGoiNangCapHopLe_KichHoatTrangThaiNangCapVaGhiThongBao()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Development");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var controller = new MomoController(ctx, service, env);

        var ipn = new MomoIpnPayload
        {
            PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
            OrderId = "UPG_U000003_PRE_20261210_002",
            RequestId = "req-002",
            Amount = 50_000,
            OrderInfo = "Nâng cấp gói Premium",
            TransId = 444555666,
            ResultCode = 0,
            Message = "Thành công",
            ResponseTime = 1765350000100,
            ExtraData = service.EncodeExtraData(new MomoExtraData { Type = "UPGRADE", MaNd = "U000003", MaGoi = "PRE" })
        };
        ipn.Signature = service.BuildIpnSignature(ipn);

        var res = await controller.SavePay(ipn);
        Assert.IsType<OkObjectResult>(res);

        var user = await ctx.NguoiDungs
            .Include(u => u.TrangThaiNangCap)
                .ThenInclude(t => t!.MaGoiNavigation)
            .FirstAsync(u => u.MaNd == "U000003");

        Assert.True(user.DangCoGoiNangCapHieuLuc());
        Assert.Equal("PRE", user.TrangThaiNangCap!.MaGoi);
        Assert.Equal(1, await ctx.ThongBaos.CountAsync(t => t.MaNd == "U000003" && t.LoaiTb == "UPGRADE"));
    }

    [Fact]
    public async Task SavePay_ResultCodeKhac0_KhongThayDoiSoDu()
    {
        using var ctx = CreateSeededDb();
        var env = new FakeEnv("Development");
        var service = new MomoPaymentService(CreateMomoConfig(placeholderKeys: true), new FakeHttpClientFactory(), env);
        var controller = new MomoController(ctx, service, env);

        var failedIpn = new MomoIpnPayload
        {
            PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
            OrderId = "DEP_U000003_CANCELLED",
            RequestId = "req-cancel",
            Amount = 100_000,
            OrderInfo = "Hủy thanh toán",
            ResultCode = 1006,
            Message = "User cancelled",
            ExtraData = service.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" })
        };
        failedIpn.Signature = service.BuildIpnSignature(failedIpn);

        var res = await controller.SavePay(failedIpn);
        Assert.IsType<OkObjectResult>(res);
        Assert.Equal(50_000m, (await ctx.ViNguoiDungs.FindAsync("U000003"))!.SoDu);
        Assert.Equal(0, await ctx.LichSuGiaoDichs.CountAsync());
    }

    // ==================== 3. UNIT TEST MANAGE, NOTIFICATION & MESS (RLS) ====================

    [Fact]
    public async Task Manage_GetTransHisOfYearVaTable_ChiTraDuLieuCuaChinhNguoiDung()
    {
        using var ctx = CreateSeededDb();
        ctx.LichSuGiaoDichs.AddRange(
            new LichSuGiaoDich { MaNd = "U000002", ThoiGian = new DateTime(2026, 3, 10), ThuVao = true, SoTien = 90_000m, SoDu = 290_000m, GhiChu = "Doanh thu lớp" },
            new LichSuGiaoDich { MaNd = "U000003", ThoiGian = new DateTime(2026, 3, 11), ThuVao = false, SoTien = 10_000m, SoDu = 40_000m, GhiChu = "Mua gói Vip" }
        );
        await ctx.SaveChangesAsync();

        var controller = new ManageController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000003", RoleCodes.RoleNameStudent) }
        };

        var yearRes = await controller.GetTransHisOfYear(2026) as JsonResult;
        Assert.NotNull(yearRes);
        var tongThu = (decimal)yearRes!.Value!.GetType().GetProperty("tongThu")!.GetValue(yearRes.Value)!;
        var tongChi = (decimal)yearRes.Value.GetType().GetProperty("tongChi")!.GetValue(yearRes.Value)!;
        Assert.Equal(0m, tongThu);
        Assert.Equal(10_000m, tongChi);

        var tableRes = await controller.GetTransHisTable() as JsonResult;
        var total = (int)tableRes!.Value!.GetType().GetProperty("total")!.GetValue(tableRes.Value)!;
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task Notification_SetDaXemThongBao_ChiDanhDauThongBaoChinhChu()
    {
        using var ctx = CreateSeededDb();
        ctx.ThongBaos.AddRange(
            new ThongBao { MaTb = "TB00001", MaNd = "U000002", ThoiGian = DateTime.Now, LoaiTb = "POST", TieuDe = "GV", NoiDung = "A", TrangThai = false },
            new ThongBao { MaTb = "TB00002", MaNd = "U000003", ThoiGian = DateTime.Now, LoaiTb = "EXAM", TieuDe = "HS", NoiDung = "B", TrangThai = false }
        );
        await ctx.SaveChangesAsync();

        var controller = new NotificationController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000003", RoleCodes.RoleNameStudent) }
        };

        // Học sinh không thể đánh dấu đã đọc thông báo của Giáo viên -> NotFound
        var otherRes = await controller.SetDaXemThongBao("TB00001");
        Assert.IsType<NotFoundObjectResult>(otherRes);
        Assert.False((await ctx.ThongBaos.FirstAsync(t => t.MaTb == "TB00001")).TrangThai);

        // Đánh dấu thông báo của chính mình -> thành công
        var ownRes = await controller.SetDaXemThongBao("TB00002");
        Assert.IsType<JsonResult>(ownRes);
        Assert.True((await ctx.ThongBaos.FirstAsync(t => t.MaTb == "TB00002")).TrangThai);
    }

    [Fact]
    public async Task MessController_GuiVaDocTinNhan1_1_CapNhatTrangThaiDaXem()
    {
        using var ctx = CreateSeededDb();
        var studentCtrl = new MessController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000003", RoleCodes.RoleNameStudent) }
        };
        var teacherCtrl = new MessController(ctx)
        {
            ControllerContext = new ControllerContext { HttpContext = CreateHttpContext("U000002", RoleCodes.RoleNameTeacher) }
        };

        // Học sinh gửi tin nhắn cho Giáo viên
        var sendRes = await studentCtrl.SendNewTinNhan("U000002", null, "Em chào cô ạ!");
        Assert.IsType<JsonResult>(sendRes);
        Assert.Equal(1, await ctx.TinNhans.CountAsync(m => m.NguoiGui == "U000003" && m.NguoiNhan == "U000002" && !m.TrangThai));

        // Giáo viên mở khung chat với Học sinh -> tự động đánh dấu đã xem
        var loadRes = await teacherCtrl.GetTinNhanTuUser("U000003");
        Assert.IsType<JsonResult>(loadRes);
        Assert.Equal(0, await ctx.TinNhans.CountAsync(m => m.NguoiNhan == "U000002" && !m.TrangThai));
    }
}
