# Hệ thống Website Dạy Học Trực Tuyến (`DayHocTrucTuyen_MVC`)

[![CI - Build & Test](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/ci.yml/badge.svg)](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/ci.yml)
[![CD - Build & Push Docker Image](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/cd.yml/badge.svg)](https://github.com/harmony-205/DayHocTrucTuyen_MVC/actions/workflows/cd.yml)

Nền tảng **Dạy Học Trực Tuyến tích hợp Mạng xã hội học tập** xây dựng bằng **ASP.NET Core 9 MVC**, **Entity Framework Core 9**, **SQL Server**, **SignalR** và quy trình **CI/CD GitHub Actions + Docker (GHCR)**.

---

## Công nghệ & Kiến trúc nổi bật

- **Backend:** ASP.NET Core 9 MVC (Root Controllers + 4 Areas: `Admin`, `Courses`, `Payment`, `User`), OpenAPI / **Swagger UI** (`/swagger`).
- **CSDL:** SQL Server + EF Core 9 (`30` bảng: `28` bảng ERD nghiệp vụ + `2` bảng `Permission` & `VaiTroQuyen` cho RBAC động).
- **Bảo mật & Phân quyền:**
  - Băm mật khẩu **PBKDF2-HMAC-SHA512** (`PasswordHasher<NguoiDung>`) có salt ngẫu nhiên + tự động Lazy Re-hash.
  - Xác thực **Google OAuth 2.0** xác minh token trực tiếp phía server qua `IHttpClientFactory` (kiểm tra `aud`/`azp` và `email_verified`).
  - **RBAC theo Permission động** (`IPermissionService` + `IMemoryCache`, `PermissionRequirement`, `PermissionHandler`, `PermissionPolicyProvider`) song song với `RolesAuthorizationHandler`.
- **Real-time:** ASP.NET Core SignalR (`ChatHub` tại `/models/ChatHub`).
- **Kiểm thử & DevOps:** xUnit + Coverlet (`XPlat Code Coverage`), Multi-stage `Dockerfile` (.NET 9), `docker-compose.yml` (App + SQL Server 2022), GitHub Actions CI/CD.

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
Truy cập ứng dụng tại `https://localhost:7150` (hoặc HTTP port hiển thị trên console) và tài liệu OpenAPI tại `/swagger`.

### 2. Chạy bằng Docker Compose (App + SQL Server)
```bash
docker compose up -d --build
```
- Ứng dụng Web: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Healthcheck: `http://localhost:8080/health`

---

## Quy trình CI/CD (GitHub Actions)

1. **CI (`.github/workflows/ci.yml`):** Tự động chạy trên mọi `push` và `pull_request` vào nhánh `main`:
   - `dotnet restore` → `dotnet build -c Release` → `dotnet test --collect:"XPlat Code Coverage"`.
   - Đính kèm artifact báo cáo coverage (`test-coverage-results`).
2. **CD (`.github/workflows/cd.yml`):** Chỉ kích hoạt tự động trên nhánh `main` sau khi workflow **CI - Build & Test** thành công (`conclusion == 'success'`):
   - Đăng nhập GitHub Container Registry (`ghcr.io`) bằng `GITHUB_TOKEN` (`packages: write`).
   - Build multi-stage Docker image và đẩy lên `ghcr.io/harmony-205/dayhoctructuyen_mvc:latest` kèm tag theo commit SHA.

```bash
docker pull ghcr.io/harmony-205/dayhoctructuyen_mvc:latest
```
