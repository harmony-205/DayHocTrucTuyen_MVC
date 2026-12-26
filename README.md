# Hệ thống Website Dạy Học Trực Tuyến (`DayHocTrucTuyen_MVC`)

[![CI - Build & Test](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/ci.yml/badge.svg)](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/ci.yml)
[![CD - Build & Push Docker Image](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/cd.yml/badge.svg)](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/cd.yml)

Nền tảng **Dạy Học Trực Tuyến tích hợp Mạng xã hội học tập** xây dựng bằng **ASP.NET Core 9 MVC**, **Entity Framework Core 9**, hỗ trợ song song **SQL Server 2022** (Local / Docker Compose) & **PostgreSQL / Neon** (Vercel), **SignalR** và quy trình **CI/CD GitHub Actions + Docker (GHCR & Vercel Container Images)**.

> Tài liệu tham chiếu chuẩn của dự án: [CLAUDE.md](CLAUDE.md) (kiến trúc & 6 quy trình nghiệp vụ chi tiết) • [TESTING.md](TESTING.md) (bộ quy tắc kiểm thử chuẩn) • [docs/TEST_CASES.md](docs/TEST_CASES.md) (55 nhóm Test Case ánh xạ 6 luồng nghiệp vụ) • [docs/postman/README.md](docs/postman/README.md) (bộ kiểm thử API Postman).

---

## Công nghệ & Kiến trúc nổi bật

- **Backend:** ASP.NET Core 9 MVC (Root Controllers + 4 Areas: `Admin`, `Courses`, `Payment`, `User`), OpenAPI / **Swagger UI** (`/swagger`).
- **CSDL (Đa nhà cung cấp — Dual Provider):** EF Core 9 (`30` bảng: `28` bảng ERD nghiệp vụ + `2` bảng `Permission` & `VaiTroQuyen` cho RBAC động):
  - **Local & Docker Compose:** **SQL Server 2022** (`DayHocTrucTuyenDb`, tự động chạy `MigrateAsync()` với 4 EF Migrations chuẩn).
  - **Cloud / Vercel:** Tự động chuyển sang **PostgreSQL (`Npgsql 9.0`)** khi có biến môi trường `POSTGRES_URL` hoặc `DATABASE_URL` (Neon Postgres), hỗ trợ parse URI `postgres://...` kèm `SSL Mode=Require`, `EnsureCreatedAsync()` và seed dữ liệu mẫu.
- **Bảo mật & Phân quyền:**
  - Băm mật khẩu **PBKDF2-HMAC-SHA512** (`PasswordHasher<NguoiDung>`) có salt ngẫu nhiên + tự động Lazy Re-hash.
  - Xác thực **Google OAuth 2.0** xác minh token trực tiếp phía server qua `IHttpClientFactory` (kiểm tra `aud`/`azp` và `email_verified`).
  - **RBAC theo Permission động** (`IPermissionService` + `IMemoryCache`, `PermissionRequirement`, `PermissionHandler`, `PermissionPolicyProvider`) song song với `RolesAuthorizationHandler`.
- **Real-time:** ASP.NET Core SignalR (`ChatHub` tại `/models/ChatHub`).
- **Kiểm thử & DevOps:** xUnit + **Moq 4.20.72** + `WebApplicationFactory<Program>` + Coverlet (`XPlat Code Coverage`), Multi-stage `Dockerfile` (GHCR) & `Dockerfile.vercel` (Vercel Container Images), `docker-compose.yml` (App + SQL Server 2022), GitHub Actions CI/CD.

---

## Chạy nhanh tại máy cục bộ (Local)

### Yêu cầu
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server 2022 (hoặc Docker Desktop)

### 1. Chạy bằng .NET CLI
```bash
dotnet restore DayHocTrucTuyen.sln
dotnet build DayHocTrucTuyen.sln
dotnet test DayHocTrucTuyen.sln --collect:"XPlat Code Coverage"
dotnet run --project DayHocTrucTuyen/DayHocTrucTuyen.csproj
```
Truy cập ứng dụng tại `https://localhost:7062` (hoặc HTTP `http://localhost:5186` theo `launchSettings.json`) và tài liệu OpenAPI tại `/swagger`.

### 2. Chạy bằng Docker Compose (App + SQL Server)
```bash
docker compose up -d --build
```
- Ứng dụng Web: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Healthcheck: `http://localhost:8080/health`

---

## Quy trình CI/CD (GitHub Actions + GHCR + Vercel Docker)

1. **CI (`.github/workflows/ci.yml`):** Tự động chạy trên mọi `push` và `pull_request` vào nhánh `main`:
   - `dotnet restore` → `dotnet build -c Release` → `dotnet test --collect:"XPlat Code Coverage"`.
   - Đính kèm artifact báo cáo coverage (`test-coverage-results`).
2. **CD (`.github/workflows/cd.yml`):** Chỉ kích hoạt tự động trên nhánh `main` sau khi workflow **CI - Build & Test** thành công (`conclusion == 'success'`), gồm 2 job nối tiếp:
   - **Job 1 — `build-and-push` (GHCR):** Đăng nhập GitHub Container Registry (`ghcr.io`) bằng `GITHUB_TOKEN` (`packages: write`), build multi-stage `Dockerfile` và đẩy lên `ghcr.io/harmony-205/dayhoctructuyen_mvc:latest` kèm tag theo commit SHA.
   - **Job 2 — `deploy-vercel` (Vercel Container Images):** Chạy sau khi `build-and-push` thành công (`needs: build-and-push`), sử dụng `Dockerfile.vercel` (lắng nghe `http://0.0.0.0:${PORT:-80}`, bật `Swagger__Enabled=true`, bật `ForwardedHeaders` và tự động kết nối **Neon Postgres** qua `POSTGRES_URL` / `DATABASE_URL`) cùng lệnh `vercel deploy --prod --yes` với 3 GitHub Secrets: `VERCEL_TOKEN`, `VERCEL_ORG_ID`, `VERCEL_PROJECT_ID`.

```bash
docker pull ghcr.io/harmony-205/dayhoctructuyen_mvc:latest
```

---

## Kiểm thử tự động (xUnit + Moq + WebApplicationFactory) & Code Coverage

Quy chuẩn kiểm thử đầy đủ được đặc tả tại [TESTING.md](TESTING.md) và bảng 55 nhóm ca kiểm thử bám sát 6 luồng nghiệp vụ nằm tại [docs/TEST_CASES.md](docs/TEST_CASES.md). Bộ kiểm thử tuân thủ mô hình **AAA (Arrange–Act–Assert)**, nguyên tắc **F.I.R.S.T**, quy ước đặt tên `TenPhuongThuc_DieuKienDauVao_KetQuaMongDoi`, sử dụng đồng bộ **`[Fact]`**, **`[Theory]` / `[InlineData]`**, kiểm thử biên (**Boundary Testing**), cô lập phụ thuộc bằng **Moq** (`Mock.Setup`, `Mock.Verify(..., Times.Once)` & `Times.Never`) và kiểm thử HTTP pipeline/RBAC thực tế qua `WebApplicationFactory<Program>`.

### Các Service Interface đã tách phục vụ DI & Mocking
- `IPermissionService` (`PermissionService`) — kiểm tra quyền RBAC động từ CSDL có cache (`PermissionHandlerMoqTests`).
- `ICourseService` (`CourseService`) — truy vấn lớp học, phân quyền sở hữu/ghi danh (Row-Level Security), chia doanh thu 90/10.
- `IExamService` (`ExamService`) — quản lý đề/câu hỏi, khởi tạo/nộp lượt thi, lưu đáp án, cấm thi, xếp loại điểm (`ExamControllerMoqTests`, `ExamAndCourseBusinessLogicTests`).
- `IDateTimeProvider` (`SystemDateTimeProvider`) — trừu tượng hóa thời gian hệ thống để kiểm thử khung giờ mở/đóng/hết giờ thi ổn định (tránh flaky test).

### Kết quả chạy `dotnet test --collect:"XPlat Code Coverage"`

```bash
dotnet test DayHocTrucTuyen.sln --collect:"XPlat Code Coverage"
```

| Chỉ số | Kết quả thực đo |
|---|---|
| **Tổng số bài test** | **232 / 232 Passed** (`178` Unit Tests + `54` Integration Tests; `0 Failed`, `0 Skipped`) |
| **Build solution** | `0 Warning(s)`, `0 Error(s)` |
| **Line Coverage (toàn assembly, gồm cả EF Migrations & Razor `.cshtml`)** | **27.64%** (`4,573 / 16,539` dòng) |
| **Branch Coverage (toàn assembly)** | **29.61%** (`992 / 3,350` nhánh) |
| **Line Coverage (mã nguồn nghiệp vụ C#, loại trừ Migrations & `.cshtml`)** | **62.58%** (`4,552 / 7,274` dòng) |

#### Độ phủ chi tiết các thành phần cốt lõi (đã tính đủ các phương thức `async`)

| Thành phần | Line Coverage | Branch Coverage | Bộ kiểm thử chính |
|---|---:|---:|---|
| `PermissionHandler` | **100.0%** (`16/16`) | **80.0%** (`8/10`) | `PermissionHandlerMoqTests` (Moq `IPermissionService`) |
| `CourseService` | **95.8%** (`69/72`) | **76.9%** (`20/26`) | `ExamAndCourseBusinessLogicTests`, `ExamControllerTests` |
| `CauHoiThi` (Entity) | **96.0%** (`24/25`) | **66.7%** (`4/6`) | `DomainAndModelTests`, `ExamAndCourseBusinessLogicTests` |
| `ViNguoiDung` (Entity) | **92.3%** (`36/39`) | **71.4%** (`10/14`) | `DomainAndModelTests`, `WalletChatMomoTests` |
| `PermissionService` | **87.8%** (`72/82`) | **84.4%** (`27/32`) | `RbacPermissionTests` |
| `PhongThi` / `LopHoc` (Entity) | **84.7%** / **84.3%** | **57.9%** / **58.3%** | `DomainAndModelTests`, `ExamControllerTests` |
| `NguoiDung` (Entity) | **81.7%** (`98/120`) | **66.7%** (`36/54`) | `DomainAndModelTests`, `SecurityUpgradesTests` |
| `ExamService` | **75.1%** (`277/369`) | **54.2%** (`77/142`) | `ExamAndCourseBusinessLogicTests`, `ExamControllerTests` |
| `ExamQuestionParser` | **70.8%** (`34/48`) | **85.0%** (`17/20`) | `ExamAndCourseBusinessLogicTests`, `ExamControllerMoqTests` |
| `ExamController` | **68.0%** (`437/643`) | **49.3%** (`134/272`) | `ExamControllerMoqTests` (Moq cô lập) + `ExamControllerTests` |
| `GoogleAuthService` / `MomoPaymentService` | **69.2%** / **67.9%** | **53.0%** / **42.1%** | `SecurityUpgradesTests`, `WalletChatMomoTests` |
