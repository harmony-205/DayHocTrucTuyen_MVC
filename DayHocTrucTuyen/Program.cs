using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Data;
using DayHocTrucTuyen.Models;
using DayHocTrucTuyen.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

// Cho phép ánh xạ DateTime Kind=Unspecified/Local sang cột timestamp without time zone trên PostgreSQL (Neon/Vercel)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký DbContext đa nhà cung cấp:
//    - Có POSTGRES_URL hoặc DATABASE_URL -> PostgreSQL (Neon Postgres trên Vercel)
//    - Mặc định ở Local / docker-compose.yml -> SQL Server (DayHocTrucTuyenDb)
var postgresUrl = DatabaseConnectionHelper.ResolvePostgresUrl(builder.Configuration);
if (!string.IsNullOrWhiteSpace(postgresUrl))
{
    var npgsqlConnStr = DatabaseConnectionHelper.NormalizePostgresConnectionString(postgresUrl);
    builder.Services.AddDbContext<DayHocTrucTuyenContext>(options =>
        options.UseNpgsql(npgsqlConnStr));
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối 'DefaultConnection' trong appsettings.json.");

    builder.Services.AddDbContext<DayHocTrucTuyenContext>(options =>
        options.UseSqlServer(connectionString));
}

// Cấu hình ForwardedHeaders để nhận đúng Scheme/IP thực sau reverse proxy (Vercel / Docker)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// 2. Đăng ký Cookie Authentication & Custom RolesAuthorizationHandler
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "DayHocTrucTuyen.Auth";
        options.Cookie.HttpOnly = true;
        options.LoginPath = "/account/getLogin";
        options.LogoutPath = "/account/LogOut";
        options.AccessDeniedPath = "/account/accessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    // Đăng ký Policy tường minh cho toàn bộ mã quyền RBAC chuẩn "tainguyen.hanhdong"
    foreach (var permission in PermissionCodes.All)
    {
        options.AddPolicy(permission.Code, policy =>
            policy.RequireAuthenticatedUser()
                  .AddRequirements(new PermissionRequirement(permission.Code)));
    }
});
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IAuthorizationHandler, RolesAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();

// 3. Đăng ký MVC, Swagger/OpenAPI, SignalR, MemoryCache & HttpContextAccessor
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DayHocTrucTuyen API",
        Version = "v1",
        Description = "Tài liệu OpenAPI / Swagger cho hệ thống Website Dạy Học Trực Tuyến (ASP.NET Core 9 MVC + RBAC động)."
    });
    options.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
});
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddHttpClient(GoogleAuthService.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient(MomoPaymentService.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IGoogleAuthService, GoogleAuthService>();
builder.Services.AddScoped<IMomoPaymentService, MomoPaymentService>();

var app = builder.Build();

// 4. Tự động Migrate & Seed dữ liệu khởi tạo cho DayHocTrucTuyenDb khi chạy ứng dụng
if (!EF.IsDesignTime)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DayHocTrucTuyenContext>();
    if (db.Database.IsRelational())
    {
        await DbInitializer.SeedAsync(db);
    }
}

var isContainerOrVercel = DatabaseConnectionHelper.IsRunningInContainerOrVercel(builder.Configuration);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Default/Error");
    if (!isContainerOrVercel)
    {
        app.UseHsts();
    }
}

// Bật Swagger UI tại /swagger (mặc định bật ở Development hoặc khi Swagger:Enabled = true)
if (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "DayHocTrucTuyen API v1");
        options.RoutePrefix = "swagger";
    });
}

// Chỉ tự redirect HTTPS khi chạy trực tiếp ngoài container/Vercel để tránh vòng lặp redirect sau reverse proxy
if (!isContainerOrVercel)
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// 5. Định tuyến cho 4 Areas (Admin, Courses, Payment, User)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// 6. Định tuyến mặc định cho Root Controllers (Default, Account, Profile)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Default}/{action=Index}/{id?}");

// 7. Định tuyến Healthcheck endpoint (cho Docker / CI / Swagger)
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "DayHocTrucTuyen" }))
    .WithName("HealthCheck")
    .WithTags("Health");

// 8. Định tuyến WebSocket SignalR Hub cho Chat thời gian thực
app.MapHub<ChatHub>("/models/ChatHub");

app.Run();

// Expose Program cho WebApplicationFactory<Program> trong Integration Tests
public partial class Program { }
