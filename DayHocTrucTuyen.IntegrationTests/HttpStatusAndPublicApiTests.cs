using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DayHocTrucTuyen.IntegrationTests;

public class HttpStatusAndPublicApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public HttpStatusAndPublicApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_TraVe200OkVaDungSchemaJson()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("DayHocTrucTuyen", doc.RootElement.GetProperty("service").GetString());
    }

    [Fact]
    public async Task SwaggerOpenApiJson_TraVe200OkVaCoThongTinApi()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("openapi", out _));
        Assert.True(doc.RootElement.TryGetProperty("paths", out _));
    }

    [Fact]
    public async Task DefaultCourses_ApiPhanTrang_TraVe200OkVaDanhSachLopHoc()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/default/courses?offset=0&limit=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
    }

    [Fact]
    public async Task AccountKtEmail_KiemTraEmailTonTaiVaChuaTonTai_TraVe200Ok()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        var existingRes = await client.GetAsync($"/account/ktEmail?email={Uri.EscapeDataString(CustomWebApplicationFactory.AdminEmail)}");
        Assert.Equal(HttpStatusCode.OK, existingRes.StatusCode);
        using (var doc = JsonDocument.Parse(await existingRes.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("exists").GetBoolean());
        }

        var missingRes = await client.GetAsync("/account/ktEmail?email=khongtontai@example.com");
        Assert.Equal(HttpStatusCode.OK, missingRes.StatusCode);
        using (var doc = JsonDocument.Parse(await missingRes.Content.ReadAsStringAsync()))
        {
            Assert.False(doc.RootElement.GetProperty("exists").GetBoolean());
        }
    }

    [Fact]
    public async Task LoginWithGoogle_ThieuHoacSaiToken_TraVe401Unauthorized()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["accessToken"] = "invalid-token-123"
        });

        var response = await client.PostAsync("/account/loginWithGoogle", form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
    }

    [Theory]
    [InlineData("/admin/user/List")]
    [InlineData("/admin/user/getList")]
    [InlineData("/admin/user/Approve")]
    [InlineData("/admin/user/GiveMoney")]
    [InlineData("/admin/room/List")]
    [InlineData("/admin/room/Report")]
    [InlineData("/user/manage/Index")]
    [InlineData("/user/notification/Detail")]
    [InlineData("/user/mess")]
    [InlineData("/profile/info/U000001")]
    [InlineData("/account/Upgrade")]
    public async Task ProtectedEndpoint_ChuaDangNhap_TraVe302RedirectDenTrangDangNhap(string url)
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains("/account/getLogin", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProfileInfo_MaNguoiDungKhongTonTai_TraVe404NotFound()
    {
        using var studentClient = await _factory.CreateAuthenticatedClientAsync(CustomWebApplicationFactory.StudentEmail);

        var response = await studentClient.GetAsync("/profile/info/U999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MomoSavePayIpn_ChuKyGiaMao_TraVe400BadRequestVaKhongCongTien()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var momoService = scope.ServiceProvider.GetRequiredService<IMomoPaymentService>();

        var forgedIpn = new MomoIpnPayload
        {
            PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
            OrderId = "DEP_U000003_FORGED_HTTP",
            RequestId = "req-http-forged",
            Amount = 500_000,
            OrderInfo = "Fake topup",
            ResultCode = 0,
            ExtraData = momoService.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" }),
            Signature = "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff"
        };

        var response = await client.PostAsJsonAsync("/payment/momo/SavePay", forgedIpn);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(99, doc.RootElement.GetProperty("resultCode").GetInt32());
    }

    [Fact]
    public async Task MomoSavePayIpn_ChuKyHopLe_TraVe200OkCongTienVaIdempotent()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();

        MomoIpnPayload validIpn;
        decimal balanceBefore;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
            var momoService = scope.ServiceProvider.GetRequiredService<IMomoPaymentService>();
            balanceBefore = (await db.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000003")).SoDu;

            validIpn = new MomoIpnPayload
            {
                PartnerCode = "MOMO_SANDBOX_PARTNER_CODE",
                OrderId = $"DEP_U000003_HTTP_{Guid.NewGuid():N}"[..32],
                RequestId = Guid.NewGuid().ToString("N"),
                Amount = 25_000,
                OrderInfo = "Nap vi qua Integration Test",
                OrderType = "momo_wallet",
                TransId = 123456789,
                ResultCode = 0,
                Message = "Success",
                PayType = "qr",
                ResponseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ExtraData = momoService.EncodeExtraData(new MomoExtraData { Type = "DEPOSIT", MaNd = "U000003" })
            };
            validIpn.Signature = momoService.BuildIpnSignature(validIpn);
        }

        // Lần 1 -> 200 OK & cộng 25,000
        var first = await client.PostAsJsonAsync("/payment/momo/SavePay", validIpn);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using (var doc = JsonDocument.Parse(await first.Content.ReadAsStringAsync()))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("resultCode").GetInt32());
            Assert.True(doc.RootElement.GetProperty("processed").GetBoolean());
        }

        // Lần 2 (retry cùng OrderId) -> 200 OK, alreadyProcessed = true, không cộng trùng
        var retry = await client.PostAsJsonAsync("/payment/momo/SavePay", validIpn);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        using (var doc = JsonDocument.Parse(await retry.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("alreadyProcessed").GetBoolean());
        }

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
            var balanceAfter = (await db.ViNguoiDungs.AsNoTracking().FirstAsync(v => v.MaNd == "U000003")).SoDu;
            Assert.Equal(balanceBefore + 25_000m, balanceAfter);
        }
    }
}
