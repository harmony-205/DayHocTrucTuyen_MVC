using System.Net;
using System.Text.Json;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DayHocTrucTuyen.IntegrationTests;

public class RbacMatrixAndAdminIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RbacMatrixAndAdminIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ==================== MA TRẬN RBAC: MỖI NHÓM QUYỀN CÓ CẢ TEST ĐƯỢC PHÉP (200) & BỊ TỪ CHỐI (403) ====================

    [Theory]
    [InlineData("/admin/user/List")]
    [InlineData("/admin/user/getList")]
    [InlineData("/admin/user/Approve")]
    [InlineData("/admin/user/getApprove")]
    [InlineData("/admin/user/GiveMoney")]
    [InlineData("/admin/user/getGiveMoney")]
    [InlineData("/admin/room/List")]
    [InlineData("/admin/room/getList")]
    [InlineData("/admin/room/Report")]
    [InlineData("/admin/room/getReport")]
    public async Task AdminRbacPolicies_AdminDuocPhepTruyCap_TraVe200Ok(string adminEndpoint)
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);

        var response = await adminClient.GetAsync(adminEndpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/admin/user/List")]
    [InlineData("/admin/user/getList")]
    [InlineData("/admin/user/Approve")]
    [InlineData("/admin/user/GiveMoney")]
    [InlineData("/admin/user/getGiveMoney")]
    [InlineData("/admin/room/List")]
    [InlineData("/admin/room/getList")]
    [InlineData("/admin/room/Report")]
    [InlineData("/admin/room/getReport")]
    public async Task AdminRbacPolicies_GiaoVienKhongCoQuyen_BiTuChoi403Forbidden(string adminEndpoint)
    {
        using var teacherClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.TeacherEmail);

        // AllowAutoRedirect = true -> Cookie Auth chuyển tới /account/accessDenied trả đúng mã 403 Forbidden
        var response = await teacherClient.GetAsync(adminEndpoint);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/admin/user/List")]
    [InlineData("/admin/user/getList")]
    [InlineData("/admin/user/Approve")]
    [InlineData("/admin/user/GiveMoney")]
    [InlineData("/admin/user/getGiveMoney")]
    [InlineData("/admin/room/List")]
    [InlineData("/admin/room/getList")]
    [InlineData("/admin/room/Report")]
    [InlineData("/admin/room/getReport")]
    public async Task AdminRbacPolicies_HocSinhKhongCoQuyen_BiTuChoi403Forbidden(string adminEndpoint)
    {
        using var studentClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.StudentEmail);

        var response = await studentClient.GetAsync(adminEndpoint);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RowLevelSecurity_HocSinhSuaHoSoAdmin_BiTuChoi403_SuaHoSoChinhMinh_DuocPhep200()
    {
        using var studentClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.StudentEmail);

        // Chặn sửa hồ sơ người khác (U000001)
        var denied = await studentClient.GetAsync("/profile/edit/U000001");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        // Được phép mở trang sửa hồ sơ chính mình (U000003)
        var allowed = await studentClient.GetAsync("/profile/edit/U000003");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task WithdrawPolicy_HocSinhGoiYcRutTien_BiTuChoi403Forbidden()
    {
        using var studentClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.StudentEmail);
        var token = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(studentClient, "/user/manage/Index");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["LoaiThanhToan"] = "MoMo",
            ["SoTaiKhoan"] = "0912345003",
            ["SoTien"] = "20000",
            ["__RequestVerificationToken"] = token
        });

        var response = await studentClient.PostAsync("/user/vi/ycRutTien", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminUsersGetList_TraVeDungCauTrucJsonBootstrapTable()
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);

        var response = await adminClient.GetAsync("/admin/user/getList?offset=0&limit=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("total").GetInt32() >= 3);
        var rows = doc.RootElement.GetProperty("rows");
        Assert.Equal(JsonValueKind.Array, rows.ValueKind);
        var first = rows[0];
        Assert.True(first.TryGetProperty("maNd", out _));
        Assert.True(first.TryGetProperty("hoTen", out _));
        Assert.True(first.TryGetProperty("email", out _));
        Assert.True(first.TryGetProperty("tenLoai", out _));
        Assert.True(first.TryGetProperty("trangThai", out _));
    }

    // ==================== LUỒNG NGHIỆP VỤ ADMIN END-TO-END QUA HTTP THẬT ====================

    [Fact]
    public async Task Admin_LockUser_TuKhoaChinhMinhTra400_KhoaVaMoKhoaHocSinhTra200()
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);
        var token = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(adminClient, "/admin/user/List");

        // 1. Tự khóa chính mình -> 400 BadRequest
        var selfLock = await adminClient.PostAsync("/admin/user/LockUser", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaNd"] = "U000001",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.BadRequest, selfLock.StatusCode);

        // 2. Khóa học sinh U000003 -> 200 OK & TrangThai = false
        var lockRes = await adminClient.PostAsync("/admin/user/LockUser", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaNd"] = "U000003",
            ["TrangThai"] = "false",
            ["LyDo"] = "Kiểm thử khóa tài khoản",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);
        using (var doc = JsonDocument.Parse(await lockRes.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.False(doc.RootElement.GetProperty("trangThai").GetBoolean());
        }

        // 3. Mở khóa lại U000003 để không ảnh hưởng các test khác
        var unlockRes = await adminClient.PostAsync("/admin/user/LockUser", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaNd"] = "U000003",
            ["TrangThai"] = "true",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.OK, unlockRes.StatusCode);
    }

    [Fact]
    public async Task Admin_SetApprove_ChapThuanHocSinhLenGiaoVien_CapNhatVaiTroVaGuiThongBao()
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);
        var token = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(adminClient, "/admin/user/Approve");

        var res = await adminClient.PostAsync("/admin/user/setApprove", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaNd"] = "U000005",
            ["Approve"] = "true",
            ["GhiChu"] = "Đạt tiêu chuẩn giảng dạy",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using (var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(1, doc.RootElement.GetProperty("trangThai").GetInt32());
        }

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
        var promoted = await db.NguoiDungs.AsNoTracking().FirstAsync(u => u.MaNd == "U000005");
        Assert.Equal(RoleCodes.GiaoVien, promoted.MaLoai);
        Assert.True(await db.ThongBaos.AnyAsync(t => t.MaNd == "U000005" && t.LoaiTb == "ADMIN"));
    }

    [Fact]
    public async Task Admin_SetGiveMoney_TuChoiRutTien_TuDongHoanTienVeViGhiLichSuVaChongXuLyTrung()
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);
        var token = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(adminClient, "/admin/user/GiveMoney");

        decimal balanceBefore;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
            balanceBefore = (await db.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000002")).SoDu;
        }

        var formFields = new Dictionary<string, string>
        {
            ["MaNd"] = "U000002",
            ["ThoiGian"] = CustomWebApplicationFactory.SeededWithdrawTime.ToString("O"),
            ["Approve"] = "false",
            ["GhiChu"] = "Sai số tài khoản MoMo",
            ["__RequestVerificationToken"] = token
        };

        // Lần 1: Từ chối -> 200 OK & hoàn đúng 50,000 VNĐ về ví U000002
        var rejectRes = await adminClient.PostAsync("/admin/user/setGiveMoney", new FormUrlEncodedContent(formFields));
        Assert.Equal(HttpStatusCode.OK, rejectRes.StatusCode);
        using (var doc = JsonDocument.Parse(await rejectRes.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.True(doc.RootElement.GetProperty("refunded").GetBoolean());
            Assert.Equal(2, doc.RootElement.GetProperty("trangThai").GetInt32());
        }

        // Lần 2: Gửi lại cùng yêu cầu -> 400 BadRequest (chống hoàn tiền trùng 2 lần!)
        var duplicateRes = await adminClient.PostAsync("/admin/user/setGiveMoney", new FormUrlEncodedContent(formFields));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateRes.StatusCode);

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
            var balanceAfter = (await db.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000002")).SoDu;
            Assert.Equal(balanceBefore + 50_000m, balanceAfter);

            var refundTx = await db.LichSuGiaoDichs
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.MaNd == "U000002" && l.ThuVao && l.SoTien == 50_000m && l.GhiChu != null && l.GhiChu.Contains("Hoàn tiền"));
            Assert.NotNull(refundTx);

            var noti = await db.ThongBaos
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.MaNd == "U000002" && t.LoaiTb == "WITHDRAW" && t.TieuDe.Contains("Từ chối"));
            Assert.NotNull(noti);
        }
    }

    [Fact]
    public async Task Admin_Room_LockRoom_SendNoti_Va_RemoveReport_HoatDongChinhXac()
    {
        using var adminClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.AdminEmail);
        var roomToken = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(adminClient, "/admin/room/List");

        // 1. Khóa lớp L000001 -> 200 OK
        var lockRes = await adminClient.PostAsync("/admin/room/LockRoom", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaLop"] = "L000001",
            ["TrangThai"] = "false",
            ["LyDo"] = "Tạm khóa kiểm tra nội dung",
            ["__RequestVerificationToken"] = roomToken
        }));
        Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);

        // Mở lại lớp L000001
        var unlockRes = await adminClient.PostAsync("/admin/room/LockRoom", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaLop"] = "L000001",
            ["TrangThai"] = "true",
            ["__RequestVerificationToken"] = roomToken
        }));
        Assert.Equal(HttpStatusCode.OK, unlockRes.StatusCode);

        // 2. Gửi thông báo từ trang Report -> 200 OK
        var reportToken = await CustomWebApplicationFactory.ExtractAntiforgeryTokenAsync(adminClient, "/admin/room/Report");
        var notiRes = await adminClient.PostAsync("/admin/room/sendNoti", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaNd"] = "U000003",
            ["TieuDe"] = "Phản hồi báo cáo BC000001",
            ["NoiDung"] = "Admin đã tiếp nhận và xử lý báo cáo của bạn.",
            ["__RequestVerificationToken"] = reportToken
        }));
        Assert.Equal(HttpStatusCode.OK, notiRes.StatusCode);

        // 3. Xóa báo cáo BC000001 -> 200 OK; xóa lần 2 -> 404 NotFound
        var removeRes = await adminClient.PostAsync("/admin/room/removeReport", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaBaoCao"] = "BC000001",
            ["__RequestVerificationToken"] = reportToken
        }));
        Assert.Equal(HttpStatusCode.OK, removeRes.StatusCode);

        var removeAgainRes = await adminClient.PostAsync("/admin/room/removeReport", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaBaoCao"] = "BC000001",
            ["__RequestVerificationToken"] = reportToken
        }));
        Assert.Equal(HttpStatusCode.NotFound, removeAgainRes.StatusCode);
    }
}
