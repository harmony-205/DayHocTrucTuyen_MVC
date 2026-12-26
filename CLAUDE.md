# CLAUDE.md — Tài liệu Ngữ cảnh Tổng thể Dự án Dạy Học Trực Tuyến

> File này là **nguồn tham chiếu chuẩn (Single Source of Truth)** phản ánh đúng **hiện trạng mã nguồn đã triển khai** của dự án *Hệ thống Website Dạy Học Trực Tuyến (`DayHocTrucTuyen_MVC`)*: mục tiêu hệ thống, phân quyền RBAC động (3 vai trò / 20 mã quyền + Row-Level Security), kiến trúc ASP.NET Core 9 MVC (Root + 4 Area + tầng Service DI), cơ sở dữ liệu **30 bảng** (`28` bảng ERD + `2` bảng RBAC), đặc tả API, **6 quy trình nghiệp vụ chi tiết** và tổng quan kiểm thử (**219 bài test tự động** + Postman Collection).
>
> Quy chuẩn kiểm thử chi tiết xem tại [TESTING.md](TESTING.md) và bảng thiết kế ca kiểm thử xem tại [docs/TEST_CASES.md](docs/TEST_CASES.md).

---

## 1. Tổng quan & Mục tiêu Hệ thống

### 1.1. Thông tin chung
- **Tên dự án:** Hệ thống Website Dạy Học Trực Tuyến (*E-Learning System tích hợp Mạng xã hội học tập*).
- **Repository:** `https://github.com/harmony-205/DayHocTrucTuyen_MVC` (Branch Protection bật trên `main`, CI/CD tự động qua GitHub Actions + GHCR).
- **Mô hình hoạt động:** C2C / B2C — kết nối Giảng viên tự do (hoặc giảng viên nhà trường) và Học sinh / Sinh viên trên một nền tảng "All-in-one".
- **Nhóm phát triển (Nhóm 32 - Lớp 68PM2 - ĐH Xây dựng Hà Nội):** Dương Quốc Việt (`0028668`), Nguyễn Lang Thế (`0025068`), Nguyễn Như Lâm (`0016268`) — GVHD: Phạm Hữu Tùng.

### 1.2. Bài toán & Mục tiêu cốt lõi
Giải quyết tình trạng **phân mảnh công cụ** trong dạy và học trực tuyến (dùng Zalo/Messenger để trao đổi, Google Forms để thi, chuyển khoản thủ công để thu học phí) thông qua 4 mục tiêu chính:
1. **Không gian học tập & thi cử tập trung:** Tổ chức lớp học tương tự Google Classroom (bảng tin, chia sẻ tài liệu PDF/tệp đính kèm) kết hợp hệ thống phòng thi trắc nghiệm trực tuyến có mật khẩu, giới hạn lượt làm bài, đếm ngược thời gian, tự động lưu đáp án và chấm điểm tự động.
2. **Mạng xã hội học tập thời gian thực (Real-time):** Tăng gắn kết qua bình luận, thả cảm xúc bài viết, ghim bài quan trọng, nhắn tin trực tiếp 1-1 và hiển thị trạng thái trực tuyến qua **SignalR**, kèm hệ thống thông báo cá nhân và yêu thích/ghé thăm hồ sơ.
3. **Tự động hóa tài chính & thương mại hóa khóa học:** Tích hợp **Ví điện tử nội bộ** và cổng thanh toán **MoMo** (nạp tiền tự động, mua gói nâng cấp tài khoản `Vip` / `SVip` / `Premium`, thu phí tham gia lớp tự động chia sẻ **90%** doanh thu cho Giáo viên, và quy trình rút tiền/hoàn tiền minh bạch).
4. **Số hóa công tác quản trị:** Cung cấp khu vực quản trị tập trung cho Admin để kiểm duyệt nâng cấp Giáo viên, khóa/mở tài khoản & lớp học, xử lý báo cáo vi phạm và duyệt yêu cầu rút tiền.

### 1.3. Phạm vi Hệ thống (Scope)
- **Trong phạm vi (In-Scope):**
  - Xác thực tài khoản (Email/Mật khẩu PBKDF2 + Lazy Re-hash từ MD5 cũ, Đăng nhập nhanh Google OAuth 2.0 xác minh token phía server, Quên/Đặt lại mật khẩu 30 phút qua Gmail SMTP kèm Dev Fallback an toàn).
  - Quản lý hồ sơ cá nhân, lượt yêu thích/ghé thăm trang cá nhân, nâng cấp gói đặc quyền (`Vip`, `SVip`, `Premium`) và đăng ký xét duyệt lên Giáo viên.
  - Quản lý lớp học (tạo lớp miễn phí hoặc thu phí, gắn thẻ `Tag`, tham gia bằng mã/bí danh, thống kê tương tác tuần, đánh giá & chấm sao lớp học, gợi ý khóa học dựa trên lịch sử truy cập).
  - Quản lý bảng tin lớp học (đăng bài, đính kèm tài liệu PDF/file theo giới hạn dung lượng gói, ghim bài, khóa bình luận, bình luận đính kèm file, thả cảm xúc).
  - Quản lý thi cử trắc nghiệm (tạo phòng thi có giờ mở/đóng, thời lượng, mật khẩu, số lượt thi, chế độ xem lại; ngân hàng câu hỏi & lời giải; làm bài tính giờ; lưu đáp án tức thời; chấm điểm tự động; xem bảng điểm; cấm thi học viên vi phạm).
  - Trò chuyện trực tuyến 1-1 qua WebSocket (`SignalR`), thông báo hệ thống (AJAX) và gửi báo cáo vi phạm.
  - Ví điện tử nội bộ, lịch sử biến động số dư, thống kê thu/chi 12 tháng (Apache ECharts), nạp tiền/mua gói qua MoMo API & IPN Webhook (xác thực chữ ký `HMAC-SHA256` + idempotency), tạo và duyệt yêu cầu rút tiền.
- **Ngoài phạm vi (Out-of-Scope):**
  - **Không** triển khai tính năng Video Call / Livestream trực tiếp.
  - **Không** cấp chứng chỉ (Certificate PDF) cuối khóa.

### 1.4. Công nghệ Sử dụng (Tech Stack — Hiện trạng)

| Tầng / Hạng mục | Công nghệ & Phiên bản hiện hành |
| :--- | :--- |
| **Backend Framework** | **ASP.NET Core 9 MVC** (C#, .NET 9), OpenAPI / **Swagger UI** (`/swagger`), Healthcheck (`/health`) |
| **Frontend UI** | Razor Views (`.cshtml`), HTML5, CSS3, JS (Fetch/AJAX + Scroll-Reveal), **Bootstrap 5.3**, **Bootstrap Icons**, **Bootstrap Table**, **Apache ECharts**, **Virtual Select** |
| **ORM & Database** | **Entity Framework Core 9** (`DayHocTrucTuyenContext`), **Microsoft SQL Server 2022** (**30 bảng**: `28` bảng ERD + `2` bảng RBAC động) |
| **Real-time** | **ASP.NET Core SignalR** (`ChatHub` tại `/models/ChatHub` cho chat 1-1 & trạng thái online) |
| **Authentication & Security** | Cookie Authentication (`AccessDeniedPath = /account/accessDenied`), **PBKDF2-HMAC-SHA512** (`PasswordHasher<NguoiDung>`) có salt 128-bit + Lazy Re-hash, **RBAC Permission động** (`IPermissionService` + `IMemoryCache`, `PermissionHandler`, `PermissionPolicyProvider`) song song `RolesAuthorizationHandler`, **Row-Level Security (`403`)** |
| **Services & DI** | `IPermissionService`, `ICourseService`, `IExamService`, `IDateTimeProvider`, `IEmailService`, `IGoogleAuthService`, `IMomoPaymentService` |
| **Third-Party Integrations** | **Google OAuth 2.0** (server-side verification qua `IHttpClientFactory`), **MoMo Payment API** (`captureWallet`, `HMAC-SHA256`, IPN `/payment/momo/SavePay`), **Gmail SMTP** (`smtp.gmail.com:587` SSL + Dev Fallback) |
| **Testing & DevOps** | **xUnit** + **Moq 4.20.72** + **Coverlet** (`XPlat Code Coverage`) + `WebApplicationFactory<Program>` (**219 tests**: `165` Unit Tests + `54` Integration Tests), **Postman Collection/Environment** (`docs/postman/`), **Docker** (`Dockerfile`, `docker-compose.yml`), **GitHub Actions CI/CD** (`.github/workflows/ci.yml`, `cd.yml` → `ghcr.io`) |

---

## 2. Phân quyền RBAC Động (3 Vai trò / 20 Mã quyền) & Row-Level Security

Hệ thống triển khai cơ chế **phân quyền 3 lớp phòng thủ**:
1. **Lớp 1 — Xác thực phiên & Trạng thái tài khoản:** Cookie Authentication (`DayHocTrucTuyen.Auth`) kèm kiểm tra trạng thái `NguoiDung.Trang_Thai == true` theo thời gian thực (tài khoản bị Admin khóa sẽ bị chặn ngay lập tức mà không chờ hết hạn Cookie).
2. **Lớp 2 — RBAC động theo mã quyền (`tainguyen.hanhdong`):** Lưu trữ tại 2 bảng `Permission` và `VaiTroQuyen`, nạp qua `IPermissionService` có bộ nhớ đệm `IMemoryCache` (vô hiệu hóa cache ngay khi đổi vai trò/khóa tài khoản) và thực thi bởi `PermissionHandler` + `PermissionPolicyProvider` (`[Authorize(Policy = ...)]` / `[RequirePermission(...)]`), chạy song song tương thích với `RolesAuthorizationHandler`.
3. **Lớp 3 — Row-Level Security (Kiểm tra sở hữu bản ghi):** Kiểm tra chặt ở tầng Controller/Service trước khi đọc/ghi dữ liệu nhạy cảm — vi phạm trả về **HTTP 403 (`ForbidResult`)**:
   - Chỉ **Giáo viên chủ lớp** (`LopHoc.Ma_ND == currentUserId`) mới được sửa lớp, ghim bài, tạo/sửa đề & câu hỏi, xem bảng điểm và cấm/gỡ cấm thi.
   - Chỉ **Học viên đã ghi danh** (`HocSinhThuocLop`) và không phải chủ lớp mới được vào phòng thi, nộp bài và xem điểm của **chính mình** (học viên ngoài lớp hoặc học viên xem điểm người khác → `403`).
   - Chỉ **chính chủ tài khoản** mới được sửa hồ sơ, đổi ảnh đại diện/ảnh bìa, đọc lịch sử giao dịch/thông báo của mình (cố gửi `Ma_ND` người khác → `403`).

### 2.1. Danh mục 20 Mã quyền RBAC chuẩn (`PermissionCodes.cs`)

| Nhóm | Mã quyền (`Code`) | Mô tả | Admin (`01`) | Giáo viên (`02`) | Học sinh (`03`) |
| :--- | :--- | :--- | :---: | :---: | :---: |
| `users` | `users.view` | Xem danh sách và hồ sơ người dùng | ✓ | - | - |
| `users` | `users.manage` | Quản lý người dùng (khóa/mở khóa, phân vai trò) | ✓ | - | - |
| `users` | `users.approve` | Phê duyệt đơn đăng ký trở thành Giáo viên | ✓ | - | - |
| `courses` | `courses.view` | Xem danh sách và tham gia lớp học trực tuyến | ✓ | ✓ | ✓ |
| `courses` | `courses.create` | Tạo mới lớp học trực tuyến | ✓ | ✓ | - |
| `courses` | `courses.edit` | Chỉnh sửa lớp học, ghim bài, quản lý học sinh trong lớp | ✓ | ✓ | - |
| `courses` | `courses.delete` | Xóa hoặc đóng lớp học | ✓ | ✓ | - |
| `courses` | `courses.manage` | Quản trị toàn bộ lớp học trên hệ thống | ✓ | - | - |
| `posts` | `posts.create` | Đăng bài viết, bình luận và thả cảm xúc trong lớp học | ✓ | ✓ | ✓ |
| `posts` | `posts.manage` | Ghim, kiểm duyệt hoặc xóa bài đăng trong lớp học | ✓ | ✓ | - |
| `exams` | `exams.take` | Tham gia làm bài thi trắc nghiệm trực tuyến | ✓ | ✓ | ✓ |
| `exams` | `exams.manage` | Tạo, chỉnh sửa phòng thi, ngân hàng câu hỏi và cấm thi | ✓ | ✓ | - |
| `grades` | `grades.view` | Xem điểm và kết quả bài thi (kèm Row-Level Security) | ✓ | ✓ | ✓ |
| `grades` | `grades.edit` | Quản lý, thống kê và xuất bảng điểm lớp học | ✓ | ✓ | - |
| `payments` | `payments.use` | Sử dụng ví cá nhân, nạp tiền, mua khóa học, nâng cấp, rút tiền | ✓ | ✓ | ✓ |
| `payments` | `payments.approve` | Phê duyệt hoặc từ chối yêu cầu rút tiền của người dùng | ✓ | - | - |
| `reports` | `reports.create` | Gửi báo cáo vi phạm lớp học hoặc nội dung | ✓ | ✓ | ✓ |
| `reports` | `reports.manage` | Xem và xử lý các báo cáo vi phạm trong hệ thống | ✓ | - | - |
| `messages` | `messages.use` | Nhắn tin trực tuyến và nhận thông báo hệ thống | ✓ | ✓ | ✓ |
| `system` | `system.config` | Cấu hình hệ thống và quản trị ma trận phân quyền RBAC | ✓ | - | - |
| **Tổng** | **20 mã quyền** | **Theo nguyên tắc Least Privilege (Đặc quyền tối thiểu)** | **20 / 20** | **13 / 20** | **7 / 20** |

### 2.2. Bảng Ma trận Phân quyền Tổng hợp (19 Use Cases & Nghiệp vụ)

| Mã UC | Chức năng / Nghiệp vụ | Học sinh (`03`) | Giáo viên (`02`) | Admin (`01`) |
| :---: | :--- | :---: | :---: | :---: |
| `UC01` | Quản trị & kiểm duyệt bài đăng toàn hệ thống | - | Chủ lớp / Chủ bài | Toàn quyền |
| `UC02` | Quản lý danh sách người dùng, khóa/mở tài khoản | - | - | Toàn quyền |
| `UC03` | Tạo/sửa lớp học (GV) & Tham gia/xem lớp học (HS) | Tham gia / Rời lớp | Tạo & Quản lý lớp | Tạo & Khóa/Mở lớp |
| `UC04` | Tổ chức không gian lớp học & quản lý thành viên | Tham gia | Tổ chức / Quản lý | Giám sát |
| `UC05` | Tham gia thi cử trực tuyến & quản lý phòng thi | Làm bài thi | Tạo & Quản lý thi | Quản lý |
| `UC06` | Quản lý tài chính hệ thống & duyệt yêu cầu rút tiền | - | - | Toàn quyền |
| `UC07` | Quản lý tài khoản cá nhân, hồ sơ, đổi mật khẩu | Có (+ ĐK Giáo viên) | Có | Có |
| `UC08` | Quản lý ví cá nhân, nạp MoMo, mua gói nâng cấp | Nạp / Mua gói | Nạp / Mua gói / Rút tiền | Có |
| `UC09` | Đăng bài giảng & chia sẻ tài liệu đính kèm (PDF) | Thảo luận (khi mở) | Có | Có |
| `UC10` | Ghim / bỏ ghim bài viết ưu tiên trong lớp | - | Chủ lớp | Có |
| `UC11` | Đánh giá & chấm sao chất lượng lớp học | Có | Có | Có |
| `UC12` | Tạo phòng thi & biên soạn ngân hàng câu hỏi | - | Chủ lớp | Có |
| `UC13` | Xem lại bài thi (HS) & Xem bảng điểm phòng thi (GV) | Xem bài mình (nếu mở) | Xem bảng điểm lớp | Có |
| `UC14` | Cấm thi / bỏ cấm thi học viên vi phạm (`BiCamThi`) | - | Chủ lớp | Có |
| `UC15` | Xem danh sách lớp học, bài viết và tải tài liệu | Thành viên lớp | Thành viên / Chủ lớp | Toàn quyền |
| `UC16` | Thả cảm xúc / hủy cảm xúc bài đăng (`CamXuc`) | Có | Có | Có |
| `UC17` | Bình luận bài viết kèm tệp đính kèm (`BinhLuan`) | Có | Có | Có |
| `UC18` | Nhắn tin trực tiếp thời gian thực (`ChatHub` + `TinNhan`) | Có | Có | Có |
| `UC19` | Tương tác mạng xã hội (yêu thích hồ sơ, báo cáo vi phạm) | Có | Có | Có |

---

## 3. Kiến trúc ASP.NET Core 9 MVC, Tầng Service DI & Tổ chức 4 Area

### 3.1. Sơ đồ Kiến trúc Tổng thể

```mermaid
flowchart TD
    subgraph Client["1. Tầng Client - Presentation Layer"]
        Browser["Trình duyệt Web (Responsive)<br/>HTML5, CSS3, JS (AJAX/Scroll-Reveal), Bootstrap 5, ECharts, Razor Views"]
    end

    subgraph App["2. Tầng Ứng dụng - ASP.NET Core 9 MVC"]
        Auth["Security & Authorization Pipeline<br/>Cookie Auth, PermissionHandler (RBAC 20 mã quyền + IMemoryCache),<br/>RolesAuthorizationHandler, AntiForgeryToken"]
        Controllers["Controllers (Root + 4 Areas: Admin, Courses, Payment, User) & ChatHub<br/>Row-Level Security (403), Swagger UI (/swagger), Health (/health)"]
        Services["Tầng Service (Dependency Injection)<br/>IPermissionService, ICourseService, IExamService, IDateTimeProvider,<br/>IEmailService, IGoogleAuthService, IMomoPaymentService"]
        Entities["Domain Entities (30 Entities + Partial Domain Methods)<br/>PBKDF2 PasswordHasher + Lazy Re-hash, chia doanh thu 90/10,<br/>tính điểm thi, kiểm tra hạn gói nâng cấp"]
        DbContext["EF Core 9 — DayHocTrucTuyenContext<br/>30 DbSets, Composite PKs/FKs, Migrations & DbInitializer"]
    end

    subgraph Data["3. Tầng Dữ liệu"]
        SQL[("Microsoft SQL Server 2022<br/>30 Bảng (28 ERD + 2 RBAC)")]
    end

    subgraph ThirdParty["4. Dịch vụ Bên thứ ba"]
        Google["Google OAuth 2.0<br/>Server-side token verification (aud/azp/email_verified)"]
        MoMo["MoMo Payment API<br/>captureWallet (HMAC-SHA256) + IPN /payment/momo/SavePay"]
        SMTP["Gmail SMTP (smtp.gmail.com:587 SSL)<br/>Link đặt lại mật khẩu 30 phút (+ Dev Fallback)"]
    end

    Browser <-->|"HTTPS / AJAX / WebSocket (SignalR)"| Auth
    Auth --> Controllers
    Controllers <--> Services
    Services <--> Entities
    Controllers <--> DbContext
    Services <--> DbContext
    DbContext <-->|"SQL / EF Migrations"| SQL
    Services <--> Google
    Services <--> MoMo
    Services --> SMTP
```

### 3.2. Cấu trúc Solution & Tầng Service (DI)

```text
DayHocTrucTuyen_Project/
├── DayHocTrucTuyen/                    # ASP.NET Core 9 MVC Web App
│   ├── Areas/
│   │   ├── Admin/                      # [Area("Admin")] — UserController, RoomController (5 trang quản trị)
│   │   ├── Courses/                    # [Area("Courses")] — RoomController, PostController, ExamController, ReportController
│   │   ├── Payment/                    # [Area("Payment")] — MomoController (Pay, Upgrade, SavePay IPN)
│   │   └── User/                       # [Area("User")] — ManageController, ViController, MessController, NotificationController
│   ├── Controllers/                    # Root: DefaultController, AccountController, ProfileController
│   ├── CustomAuthorization/            # PermissionCodes, PermissionRequirement, PermissionHandler, PermissionPolicyProvider, RolesAuthorizationHandler
│   ├── Services/                       # 7 cặp Interface/Implementation đăng ký DI trong Program.cs:
│   │   ├── IPermissionService.cs / PermissionService.cs
│   │   ├── ICourseService.cs     / CourseService.cs
│   │   ├── IExamService.cs       / ExamService.cs
│   │   ├── IDateTimeProvider.cs  (SystemDateTimeProvider — cô lập thời gian cho Unit Test)
│   │   ├── IEmailService         / EmailService.cs
│   │   ├── IGoogleAuthService    / GoogleAuthService.cs
│   │   └── IMomoPaymentService.cs / MomoPaymentService.cs
│   ├── Models/
│   │   ├── Entities/                   # 30 bảng Entity + thư mục Domain/ chứa Rich Domain Methods
│   │   ├── DayHocTrucTuyenContext.cs   # EF Core 9 DbContext + DayHocTrucTuyenContext.Helpers.cs
│   │   └── ChatHub.cs                  # SignalR Hub (/models/ChatHub)
│   ├── Data/                           # DbInitializer.cs (Seed dữ liệu mẫu + 20 mã quyền RBAC)
│   ├── Migrations/                     # EF Core Migrations (gồm PK kép LichSuTruyCap, Mat_Khau 255, bảng RBAC)
│   ├── ViewModels/                     # Auth, Public, Profile, Courses, User, Admin, Layout
│   ├── Views/                          # 3 Master Layouts (_PublicLayout, _AuthLayout, _AppLayout), ViewComponents, Partials
│   └── wwwroot/                        # CSS (tokens, public, auth, app-social) & JS (exam-runner, admin-pages, user-manage, user-mess, public-animations...)
├── DayHocTrucTuyen.Tests/              # 165 Unit Tests (xUnit + Moq 4.20.72 + EF InMemory)
├── DayHocTrucTuyen.IntegrationTests/   # 54 Integration Tests (WebApplicationFactory<Program> + InMemory DB)
├── docs/                               # Phân tích, ERD, 18 ảnh Prototype, Postman Suite, TEST_CASES.md
├── .github/workflows/                  # ci.yml (Build + Test + XPlat Coverage) & cd.yml (GHCR Docker push)
├── CLAUDE.md                           # Tài liệu ngữ cảnh tổng thể & 6 quy trình nghiệp vụ chuẩn
├── TESTING.md                          # Bộ quy tắc kiểm thử chuẩn (Unit Test + API/Integration Test)
└── README.md                           # Hướng dẫn chạy Local/Docker, CI/CD badge & báo cáo Code Coverage
```

---

## 4. Cấu trúc Cơ sở dữ liệu (30 Bảng SQL Server = 28 Bảng ERD + 2 Bảng RBAC)

### Nhóm A — Người dùng, Phân quyền & Hồ sơ cá nhân (7 bảng ERD + 2 bảng RBAC)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **1** | `LoaiND` | `Ma_Loai` | — | `Ten_Loai` | 3 vai trò chuẩn: `01` (Admin), `02` (Giáo viên), `03` (Học sinh). |
| **2** | `NguoiDung` | `Ma_ND` | `Ma_Loai` → `LoaiND` | `Ho_Lot`, `Ten`, `Ngay_Sinh`, `Gioi_Tinh`, `SDT`, `Email`, `Mat_Khau` (`varchar(255)`), `Img_Avt`, `Img_BG`, `Trang_Thai`, `Mo_Ta`, `Ngay_Tao`, `Bi_Danh` | `Ma_ND` dạng `U000001`...; `Mat_Khau` băm **PBKDF2** có salt (hỗ trợ Lazy Re-hash từ MD5 cũ); `Trang_Thai = false` là tài khoản bị khóa. |
| **3** | `PheDuyet` | `Ma_ND` | `Ma_ND` → `NguoiDung` | `Ngay_Dang_Ky`, `Trang_Thai` (`0`/`1`/`2`), `Ghi_Chu` | Hồ sơ xét duyệt lên Giáo viên (`0`: Chờ duyệt, `1`: Đã chấp thuận, `2`: Đã từ chối kèm `Ghi_Chu`). |
| **4** | `GoiNangCap` | `Ma_Goi` | — | `Ten_Goi`, `Gia_Tien`, `Hieu_Luc`, `Mo_Ta` | `VIP` (10.000đ / 1 tháng), `SVIP` (30.000đ / 6 tháng), `PRE` (50.000đ / 12 tháng). |
| **5** | `TrangThaiNangCap` | `Ma_ND` | `Ma_ND` → `NguoiDung`, `Ma_Goi` → `GoiNangCap` | `Ngay_Dang_Ky` | Ghi nhận gói đặc quyền hiện tại và ngày kích hoạt để kiểm tra còn hiệu lực. |
| **6** | `ThichTrang` | `Ma_YT` | `Nguoi_Dung`, `Nguoi_Thich` → `NguoiDung` | `Thoi_Gian` | Lượt yêu thích trang hồ sơ cá nhân (chặn tự thích chính mình). |
| **7** | `XemTrang` | `Ma_XT` | `Nguoi_Xem` → `NguoiDung` | `Thoi_Gian`, `Nguoi_Dung` | Lịch sử ghé thăm trang hồ sơ người dùng khác (không ghi khi tự xem hồ sơ mình). |
| **29** | `Permission` *(RBAC)* | `Id` *(Identity)* | — | `Code` *(Unique)*, `Group_Name`, `Description` | Danh mục **20 mã quyền động** chuẩn `tainguyen.hanhdong`. |
| **30** | `VaiTroQuyen` *(RBAC)* | `(Ma_Loai, Permission_Id)` | `Ma_Loai` → `LoaiND`, `Permission_Id` → `Permission` | — | Bảng trung gian N–N gán quyền động cho từng vai trò (`01`: 20, `02`: 13, `03`: 7). |

### Nhóm B — Lớp học, Thẻ chủ đề & Đánh giá (6 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **8** | `Tag` | `Ma_Tag` | — | `Ten_Tag` | Danh mục thẻ chủ đề khóa học (`T01`..`T12`). |
| **9** | `LopHoc` | `Ma_Lop` | `Ma_ND` → `NguoiDung` | `Ngay_Tao`, `Ten_Lop`, `Bi_Danh`, `Gia_Tien`, `Mo_Ta`, `Trang_Thai`, `Img_Bia` | Lớp học do Giáo viên (`Ma_ND`) làm chủ lớp; `Bi_Danh` duy nhất (`xxx-xxx-xxx` hoặc slug); `Gia_Tien = 0` là miễn phí. |
| **10** | `LopThuocTag` | `Id` | `Ma_Tag` → `Tag`, `Ma_Lop` → `LopHoc` | — | Bảng trung gian N–N gắn nhiều thẻ chủ đề cho một lớp học. |
| **11** | `HocSinhThuocLop` | `(Ma_ND, Ma_Lop)` | `Ma_ND` → `NguoiDung`, `Ma_Lop` → `LopHoc` | `Ngay_Tham_Gia` | Danh sách học viên đã ghi danh vào lớp. |
| **12** | `DanhGiaLop` | `Ma_DG` | `Ma_ND` → `NguoiDung`, `Ma_Lop` → `LopHoc` | `Thoi_Gian`, `Muc_Do`, `Ghi_Chu` | Đánh giá chất lượng lớp học (`Muc_Do`: 1–5 sao, `Ghi_Chu`: nhận xét). |
| **13** | `LichSuTruyCap` | `(Thoi_Gian, Ma_ND, Ma_Lop)` | `Ma_ND` → `NguoiDung`, `Ma_Lop` → `LopHoc` | — | Khóa chính kép 3 cột tránh trùng thời điểm khi nhiều người truy cập đồng thời; phục vụ gợi ý khóa học. |

### Nhóm C — Bảng tin Lớp học & Tương tác Bài viết (4 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **14** | `BaiDang` | `Ma_Bai` | `Ma_Lop` → `LopHoc`, `Ma_ND` → `NguoiDung` | `Thoi_Gian`, `Noi_Dung`, `Dinh_Kem`, `Trang_Thai` | Bài đăng bảng tin; `Dinh_Kem` lưu tệp tài liệu; `Trang_Thai = false` là khóa bình luận. |
| **15** | `Ghim` | `Ma_Bai` | `Ma_Bai` → `BaiDang` | `Thoi_Gian` | Đánh dấu bài viết được chủ lớp ghim vào mục "Quan trọng". |
| **16** | `BinhLuan` | `(Ma_Bai, Ma_ND, Thoi_Gian)` | `Ma_Bai` → `BaiDang`, `Ma_ND` → `NguoiDung` | `Noi_Dung`, `Dinh_Kem` | Bình luận dưới bài đăng, hỗ trợ tệp đính kèm. |
| **17** | `CamXuc` | `(Ma_ND, Ma_Bai)` | `Ma_ND` → `NguoiDung`, `Ma_Bai` → `BaiDang` | `Thoi_Gian` | Cảm xúc (Like/Tim) mỗi người tối đa 1 lượt/bài. |

### Nhóm D — Thi cử Trắc nghiệm Trực tuyến (5 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **18** | `PhongThi` | `Ma_Phong` | `Ma_Lop` → `LopHoc` | `Ten_Phong`, `Ngay_Tao`, `Mat_Khau`, `Ngay_Mo`, `Ngay_Dong`, `Luot_Thi`, `Xem_Lai`, `Thoi_Luong` | Cấu hình phòng thi (`Thoi_Luong`: 1–360 phút, `Luot_Thi`: 1–100 lượt, cờ `Xem_Lai`). |
| **19** | `CauHoiThi` | `(STT, Ma_Phong)` | `Ma_Phong` → `PhongThi` | `Cau_Hoi`, `Loi_Giai`, `Dap_An` | Câu hỏi trắc nghiệm, đáp án đúng chuẩn hóa (`A` hoặc `A,C`) và lời giải chi tiết. |
| **20** | `ThoiGianLamBai` | `(Ma_ND, Ma_Phong, Lan_Thu)` | `Ma_ND` → `NguoiDung`, `Ma_Phong` → `PhongThi` | `Bat_Dau`, `Ket_Thuc` | Mốc bắt đầu & kết thúc của từng lượt thi (`Ket_Thuc == null` là lượt đang làm dở). |
| **21** | `CauTraLoi` | `(STT, Ma_Phong, Ma_ND, Lan_Thu)` | `(STT, Ma_Phong)` → `CauHoiThi`, `Ma_ND` → `NguoiDung` | `Dap_An` | Đáp án học viên lưu tức thời cho từng câu ở lượt `Lan_Thu`. |
| **22** | `BiCamThi` | `(Ma_ND, Ma_Phong)` | `Ma_ND` → `NguoiDung`, `Ma_Phong` → `PhongThi` | `Ly_Do` | Học viên bị chủ lớp cấm tham gia phòng thi cụ thể kèm lý do. |

### Nhóm E — Ví Điện tử & Giao dịch Tài chính (3 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **23** | `ViNguoiDung` | `Ma_ND` | `Ma_ND` → `NguoiDung` | `So_Du`, `Ngay_Mo`, `Trang_Thai` | Ví điện tử nội bộ 1–1 với người dùng (`So_Du` đơn vị VNĐ). |
| **24** | `LichSuGiaoDich` | `(Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung` | `Thu_Vao`, `So_Tien`, `So_Du`, `Ghi_Chu` | Sao kê từng biến động số dư ví (`Thu_Vao = true/false`, `So_Du` sau giao dịch). |
| **25** | `YeuCauThanhToan` | `(Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung` | `Loai_Thanh_Toan`, `So_Tai_Khoan`, `So_Tien`, `Trang_Thai` (`0`/`1`/`2`), `Ghi_Chu` | Yêu cầu rút tiền (`0`: Chờ xử lý, `1`: Đã chuyển tiền, `2`: Từ chối & hoàn tiền). |

### Nhóm F — Tin nhắn, Thông báo & Báo cáo Vi phạm (3 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột chính còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **26** | `TinNhan` | `ID` | `Nguoi_Gui`, `Nguoi_Nhan` → `NguoiDung` | `Thoi_Gian`, `Noi_Dung`, `Trang_Thai` | Lưu tin nhắn 1-1 đồng bộ với `ChatHub` (`Trang_Thai`: đã đọc/chưa đọc). |
| **27** | `ThongBao` | `(Ma_TB, Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung` | `Loai_TB`, `Tieu_De`, `Noi_Dung`, `Trang_Thai`, `Lien_Ket` | Thông báo cá nhân (`EXAM`, `JOIN`, `POST`, `WITHDRAW`, `ADMIN`, `UPGRADE`...). |
| **28** | `BaoCao` | `Ma_Bao_Cao` | `Ma_ND` → `NguoiDung` | `Thoi_Gian`, `Chi_Muc`, `Noi_Dung`, `Ghi_Chu` | Báo cáo vi phạm từ người dùng gửi tới khu vực quản trị Admin. |

---

## 5. Mô tả Quy trình Nghiệp vụ Chi tiết (6 Luồng Chính)

Phần này đặc tả chuẩn 6 luồng nghiệp vụ cốt lõi làm căn cứ trực tiếp cho phát triển mã nguồn, bảo mật và thiết kế bộ ca kiểm thử ([docs/TEST_CASES.md](docs/TEST_CASES.md)).

### Luồng 1 — Xác thực, PBKDF2 Lazy Re-hash, Google OAuth & Quên mật khẩu
- **Tác nhân:** Khách vãng lai (chưa đăng nhập), Người dùng đã đăng nhập (Học sinh / Giáo viên / Admin), dịch vụ ngoài (Google OAuth 2.0, Gmail SMTP).
- **Tiền điều kiện:** Người dùng truy cập các endpoint công khai thuộc `AccountController` (`/account/getLogin`, `/account/createAccount`, `/account/loginWithGoogle`, `/account/getForgotPassword`, `/account/resetpassword/{token}`) hoặc đã đăng nhập để đổi mật khẩu (`/account/changePass`).
- **Các bước xử lý:**
  1. **Đăng ký (`/account/createAccount`):** Validate `RegisterVM` (Email hợp lệ, mật khẩu ≥ 6 ký tự, khớp `NhapLaiMatKhau`) → kiểm tra trùng Email (không phân biệt hoa/thường) → sinh `Ma_ND` mới (`Uxxxxxx`), gán mặc định `Ma_Loai = "03"` (Học sinh), `Trang_Thai = true` → băm mật khẩu bằng **PBKDF2-HMAC-SHA512 có salt 128-bit** (`DatMatKhauMoi`) → khởi tạo `ViNguoiDung` số dư `0 VNĐ` (`Trang_Thai = true`) → cấp phiên Cookie và chuyển hướng `/` kèm gợi ý nhận quà chào mừng.
  2. **Đăng nhập thường (`/account/getLogin`):** Tìm `NguoiDung` theo Email → đối chiếu mật khẩu (`KiemTraMatKhau` hỗ trợ cả PBKDF2 lẫn MD5 legacy) → kiểm tra `Trang_Thai == true` → nếu hash cũ là MD5 (`LaHashMd5Cu`) thì tự động **Lazy Re-hash** sang PBKDF2 và lưu DB → cấp Cookie (`DayHocTrucTuyen.Auth`) chứa `NameIdentifier`, `Name`, `Email`, `Role`.
  3. **Đăng nhập Google (`/account/loginWithGoogle`):** Client gửi `access_token` hoặc `id_token` → Server gọi `IGoogleAuthService.VerifyTokenAsync` xác minh trực tiếp với Google (`tokeninfo`/`userinfo`), kiểm tra khớp `aud`/`azp` của ứng dụng và `email_verified == true` → **chỉ tin email trả về từ Google** (bỏ qua mọi email giả mạo phía client) → nếu chưa có tài khoản thì tự tạo `NguoiDung` (`03`) + `ViNguoiDung` (`0đ`) → cấp Cookie.
  4. **Quên & Đặt lại mật khẩu (`/account/getForgotPassword` → `/account/resetpassword/{token}` → `/account/setResetPassword`):** Kiểm tra Email tồn tại → sinh token ngẫu nhiên 256-bit (Base64Url), lưu vào `IMemoryCache` với khóa `pwd_reset:{token}` và TTL **30 phút** → gửi email HTML qua Gmail SMTP (ở môi trường Development chưa cấu hình SMTP, kích hoạt **Dev Fallback** hiển thị link reset trên màn hình) → khi người dùng nhập mật khẩu mới hợp lệ, băm lại bằng PBKDF2, lưu DB và **xóa ngay token khỏi cache** (chống dùng lại).
  5. **Đổi mật khẩu (`/account/changePass`):** Xác nhận mật khẩu hiện tại đúng → cập nhật hash PBKDF2 mới.
- **Chuyển đổi trạng thái:**
  - `Chưa có TK` → `Hoạt động (Trang_Thai=true, Ma_Loai="03", Vi=0đ)` (Đăng ký / Google lần đầu).
  - `Mật khẩu MD5 legacy` → `Mật khẩu PBKDF2 salted` (Lazy Re-hash khi đăng nhập thành công).
  - `ResetToken: Chưa tạo` → `Active trong Cache (30 phút)` → `Đã hủy sau 1 lần dùng / Hết hạn`.
- **Các trường hợp ngoại lệ:**
  - Trùng Email khi đăng ký → trả `View` kèm lỗi `ModelState`, không tạo bản ghi mới.
  - Sai mật khẩu hoặc tài khoản bị khóa (`Trang_Thai = false`) → từ chối đăng nhập, không cấp Cookie.
  - Token Google thiếu, giả mạo, sai `aud`/`azp` hoặc `email_verified = false` → trả `401 Unauthorized`.
  - Token quên mật khẩu sai, đã sử dụng hoặc hết hạn 30 phút → bật `ViewData["InvalidToken"] = true`, không thay đổi mật khẩu.
  - Đã đăng nhập nhưng thiếu quyền truy cập tài nguyên → chuyển hướng `/account/accessDenied` trả **HTTP 403**.

### Luồng 2 — Đăng ký & Phê duyệt nâng cấp Giáo viên
- **Tác nhân:** Học sinh (`Ma_Loai = "03"`), Quản trị viên (`Admin`, có quyền `users.approve` / `users.manage`).
- **Tiền điều kiện:** Người gửi yêu cầu phải có vai trò **Học sinh** đang hoạt động (`Trang_Thai = true`); người duyệt phải là **Admin**.
- **Các bước xử lý:**
  1. **Gửi hồ sơ (`/profile/regisTeacher`):** Kiểm tra vai trò là Học sinh (Giáo viên/Admin gọi bị `403 Forbid`) → tạo mới hoặc cập nhật bản ghi `PheDuyet` với `Trang_Thai = 0` (*Chờ duyệt*), `Ngay_Dang_Ky = DateTime.Now`, xóa lý do từ chối cũ (nếu gửi lại).
  2. **Theo dõi / Hủy / Xem lý do (`/profile/getStateTeacher`, `/profile/cancelTeacher`, `/profile/viewReason`):** Học sinh kiểm tra trạng thái hiện tại, hủy đơn khi còn ở `Trang_Thai = 0`, hoặc xem `PheDuyet.Ghi_Chu` khi bị từ chối (`Trang_Thai = 2`).
  3. **Admin xét duyệt (`/admin/user/Approve`, `/admin/user/getApprove`, `/admin/user/setApprove`):**
     - **Chấp thuận (`Approve = true`):** Đổi `PheDuyet.Trang_Thai = 1`, nâng `NguoiDung.Ma_Loai = "02"` (Giáo viên), lưu `ThongBao` chúc mừng, và gọi **`_permissionService.InvalidateUserCache(targetId)`** để tài khoản nhận đủ 13 quyền Giáo viên ngay lập tức mà không cần đăng nhập lại.
     - **Từ chối (`Approve = false`):** Bắt buộc có `Ghi_Chu` lý do → đổi `PheDuyet.Trang_Thai = 2`, giữ nguyên `Ma_Loai = "03"`, gửi `ThongBao` kèm lý do để học sinh xem và nộp lại sau.
- **Chuyển đổi trạng thái (`PheDuyet.Trang_Thai` & `NguoiDung.Ma_Loai`):**
  - `Chưa đăng ký` → `0 (Chờ duyệt)` → *(Hủy)* → `Đã xóa bản ghi`.
  - `0 (Chờ duyệt)` → *(Admin chấp thuận)* → `1 (Đã chấp thuận)` + `NguoiDung.Ma_Loai: "03" → "02"`.
  - `0 (Chờ duyệt)` → *(Admin từ chối)* → `2 (Đã từ chối)` + giữ `Ma_Loai = "03"` → *(Học sinh gửi lại)* → `0 (Chờ duyệt)`.
- **Các trường hợp ngoại lệ:**
  - Giáo viên hoặc Admin gọi API đăng ký/hủy/xem trạng thái Giáo viên → `403 Forbid`.
  - Người không có quyền Admin gọi `/admin/user/setApprove` → `403 Forbidden`.
  - Admin từ chối nhưng bỏ trống lý do (`Ghi_Chu`) → `400 BadRequest`.
  - Admin xử lý lại hồ sơ đã có `Trang_Thai != 0` → `400 BadRequest` (chống xử lý trùng).
  - Không tìm thấy hồ sơ `PheDuyet` → `404 NotFound`.

### Luồng 3 — Tạo lớp học, Tham gia & Chia doanh thu 90/10
- **Tác nhân:** Giáo viên chủ lớp / Admin (quyền `courses.create`, `courses.edit`), Học viên (quyền `courses.view`).
- **Tiền điều kiện:** Giáo viên đã đăng nhập & còn hoạt động; khi tham gia lớp thu phí, ví học viên phải hoạt động (`ViNguoiDung.Trang_Thai = true`) và `So_Du >= Gia_Tien`.
- **Các bước xử lý:**
  1. **Tạo lớp (`/courses/room/createRoom`):** Validate tên lớp, học phí `>= 0`, sinh `Ma_Lop` (`Lxxxxxx`) và `Bi_Danh` duy nhất (`xxx-xxx-xxx`), lưu ảnh bìa và các thẻ `LopThuocTag`, đặt `Trang_Thai = true`.
  2. **Chỉnh sửa lớp (`/courses/room/editRoom`):** Kiểm tra Row-Level Security (`lop.Ma_ND == currentUserId`) → cập nhật tên, bí danh (kiểm tra không trùng lớp khác), học phí, mô tả, ảnh bìa và đồng bộ `LopThuocTag`.
  3. **Xem chi tiết lớp (`/courses/room/detail/{id}`):** Ghi nhận `LichSuTruyCap(Thoi_Gian, Ma_ND, Ma_Lop)` phục vụ gợi ý khóa học → nếu chưa phải thành viên/chủ lớp/Admin thì hiển thị **Màn 16** (yêu cầu tham gia + gợi ý "Dành cho bạn"); nếu đã là thành viên thì hiển thị **Màn 17** (bảng tin 3 cột).
  4. **Tham gia lớp & Chia doanh thu 90/10 (`/courses/room/setJoinRoom`):**
     - Kiểm tra `LopHoc.Trang_Thai == true` và chưa ghi danh.
     - Nếu `Gia_Tien > 0`: kiểm tra ví học viên hoạt động & `So_Du >= Gia_Tien` → **trừ 100% `Gia_Tien`** ở ví học viên (ghi `LichSuGiaoDich` chi ra) → tính `DoanhThuGV = Round(Gia_Tien * 0.90)` (nền tảng giữ `10%`) → **cộng 90% vào ví Giáo viên chủ lớp** (ghi `LichSuGiaoDich` thu vào).
     - Thêm bản ghi `HocSinhThuocLop(Ma_ND, Ma_Lop, Ngay_Tham_Gia)` và gửi `ThongBao` (`JOIN`) cho chủ lớp.
  5. **Rời lớp (`/courses/room/setLeaveRoom`) & Đánh giá lớp (`/courses/room/Rating`):** Học viên rời lớp sẽ xóa bản ghi `HocSinhThuocLop`; thành viên lớp được chấm sao (`1–5`) và nhận xét vào `DanhGiaLop`.
- **Chuyển đổi trạng thái:**
  - `Khách/Ngoài lớp (Màn 16)` → *(SetJoinRoom thành công)* → `Thành viên lớp (Màn 17)` → *(SetLeaveRoom)* → `Ngoài lớp`.
  - Lớp có phí: `ViHV -= GiaTien`, `ViGV += 90% * GiaTien`, `Nền tảng giữ 10% * GiaTien`.
- **Các trường hợp ngoại lệ:**
  - Học sinh gọi `/courses/room/createRoom` hoặc `/courses/room/editRoom` → `403 Forbidden`.
  - Giáo viên khác (không phải chủ lớp) cố sửa lớp → `403 ForbidResult` (Row-Level Security).
  - Lớp học đang bị khóa (`Trang_Thai = false`) → từ chối tham gia, không đổi ví.
  - Học viên không đủ số dư ví hoặc ví bị khóa → `400 BadRequest` (`insufficientBalance = true`), không trừ tiền và không ghi danh.
  - Giáo viên chủ lớp cố tự rời lớp do mình tạo → từ chối (`400 BadRequest`).

### Luồng 4 — Ví nội bộ, Nạp/Mua gói MoMo IPN & Rút tiền/Hoàn tiền
- **Tác nhân:** Học sinh / Giáo viên (quyền `payments.use`), Giáo viên / Admin (rút tiền), Admin (quyền `payments.approve`), Cổng thanh toán MoMo (IPN Webhook).
- **Tiền điều kiện:** Người dùng có `ViNguoiDung` đang hoạt động (`Trang_Thai = true`); MoMo cấu hình `PartnerCode`, `AccessKey`, `SecretKey` (hoặc Dev Sandbox ở môi trường Development).
- **Các bước xử lý:**
  1. **Xem số dư & Biểu đồ thu/chi (`/user/manage/Index`, `/user/manage/getTransHisTable`, `/user/manage/getTransHisOfYear`, `/user/vi/checkSoDu`):** Chỉ trả dữ liệu sao kê của chính tài khoản đăng nhập.
  2. **Nạp tiền / Mua gói qua MoMo (`/payment/momo/Pay`, `/payment/momo/Upgrade` → `/payment/momo/SavePay`):**
     - Server tạo mã đơn `orderId` (gắn tiền tố/extraData phân biệt nạp ví vs mua gói `VIP`/`SVIP`/`PRE`), ký `HMAC-SHA256`, gửi request `captureWallet` tới MoMo và chuyển hướng người dùng tới `payUrl` (trên Production nếu thiếu cấu hình MoMo sẽ chặn, **không** cho Dev Fallback).
     - Khi MoMo gọi ngược IPN `/payment/momo/SavePay`: xác minh chữ ký `HMAC-SHA256` (`IMomoPaymentService.VerifyIpnSignature`) → kiểm tra `resultCode == 0` → kiểm tra **Idempotency** (đơn `orderId` đã ghi nhận trong `LichSuGiaoDich` thì bỏ qua, không cộng tiền lần 2) → cộng số dư ví (nạp tiền) hoặc kích hoạt/gia hạn `TrangThaiNangCap` (mua gói) + ghi `LichSuGiaoDich` + gửi `ThongBao`.
  3. **Mua gói nâng cấp trực tiếp bằng ví (`/account/Upgrade` POST):** Kiểm tra số dư ví → trừ tiền gói (`10k`/`30k`/`50k`) → cập nhật `TrangThaiNangCap` → ghi `LichSuGiaoDich` + `ThongBao`.
  4. **Tạo yêu cầu rút tiền (`/user/vi/ycRutTien`):** Kiểm tra vai trò `Teacher`/`Admin` + quyền `payments.use` + ví hoạt động + `So_Du >= SoTien` → **tạm trừ ngay `SoTien` khỏi `ViNguoiDung`** (chống rút trùng vượt số dư) → ghi `LichSuGiaoDich` chi ra + tạo `YeuCauThanhToan(Trang_Thai = 0)` + gửi `ThongBao`.
  5. **Admin duyệt / từ chối rút tiền (`/admin/user/GiveMoney`, `/admin/user/setGiveMoney`):**
     - Kiểm tra `Trang_Thai == 0` (chống xử lý/hoàn tiền 2 lần).
     - **Chấp thuận (`Approve = true`):** Đổi `Trang_Thai = 1`, giữ nguyên số dư (vì đã tạm trừ), gửi `ThongBao` đã chuyển khoản.
     - **Từ chối (`Approve = false`):** Đổi `Trang_Thai = 2`, lưu lý do `Ghi_Chu`, **tự động cộng hoàn đúng `SoTien` vào `ViNguoiDung`**, ghi `LichSuGiaoDich` hoàn tiền và gửi `ThongBao`.
- **Chuyển đổi trạng thái (`YeuCauThanhToan.Trang_Thai`):**
  - `Tạo yêu cầu` → `0 (Chờ xử lý, đã tạm trừ ví)` → *(Admin duyệt)* → `1 (Đã chuyển tiền)`.
  - `0 (Chờ xử lý)` → *(Admin từ chối)* → `2 (Từ chối & tự động hoàn tiền về ví)`.
- **Các trường hợp ngoại lệ:**
  - Chữ ký MoMo IPN sai hoặc dữ liệu bị sửa → trả `400 BadRequest`, không cộng tiền/không kích hoạt gói.
  - MoMo IPN trả `resultCode != 0` (hủy/thất bại) → không thay đổi số dư.
  - MoMo IPN gửi trùng cùng `orderId` → xử lý idempotent (trả `200`, chỉ cộng tiền đúng 1 lần).
  - Học sinh gọi `/user/vi/ycRutTien` → `403 Forbidden`; ví bị khóa hoặc rút vượt số dư → `400 BadRequest`.
  - Admin gọi `setGiveMoney` trên yêu cầu đã có `Trang_Thai != 0` → `400 BadRequest` (chống hoàn tiền 2 lần).

### Luồng 5 — Phòng thi Trắc nghiệm, 4 Điều kiện vào thi, Chấm điểm & Cấm thi
- **Tác nhân:** Giáo viên chủ lớp (quyền `exams.manage`, `grades.edit`), Học viên đã ghi danh vào lớp (quyền `exams.take`, `grades.view`).
- **Tiền điều kiện:** Giáo viên phải là chủ lớp (`ICourseService.CanManageCourse`); Học viên phải nằm trong `HocSinhThuocLop` và không phải chủ lớp (`ICourseService.CanTakeExamInCourse`).
- **Các bước xử lý:**
  1. **Quản lý phòng thi & câu hỏi (`/courses/exam/List/{id}`, `Manage/{id}`, `createExam`, `editExam`, `createQuest`, `editQuest`, `getQuestEdit`, `deleteQuest`):**
     - Validate `NgayDong > NgayMo`, `ThoiLuong ∈ [1, 360]`, `LuotThi ∈ [1, 100]` → sinh `Ma_Phong` (`Pxxxxxx`), phát `ThongBao` (`EXAM`) tới toàn bộ học viên lớp.
     - Thêm/sửa/xóa câu hỏi (`CauHoiThi`), chuẩn hóa đáp án (`CauHoiThi.ChuanHoaDapAn`, hỗ trợ 1 hoặc nhiều đáp án như `A,C`).
  2. **Chuẩn bị & Bắt đầu làm bài (`/courses/exam/preExam/{id}`, `ktMatKhau`, `setWorkExam`):**
     - Kiểm tra lớp còn hoạt động (`Trang_Thai = true`) và đề đã có ít nhất 1 câu hỏi (`CauHoiThis.Count > 0`).
     - Kiểm tra **đủ 4 điều kiện vào thi bắt buộc**:
       1. Không có bản ghi trong `BiCamThi(Ma_ND, Ma_Phong)`.
       2. Thời điểm hiện tại (`_clock.Now`) nằm trong khung giờ mở `[Ngay_Mo, Ngay_Dong]`.
       3. Nhập đúng `Mat_Khau` nếu phòng thi có đặt mật khẩu (`CoMatKhau == true`).
       4. Số lượt đã làm trong `ThoiGianLamBai` nhỏ hơn `PhongThi.Luot_Thi`.
     - Nếu học viên còn một lượt dang dở (`Ket_Thuc == null`) và chưa quá `Deadline = min(Bat_Dau + Thoi_Luong, Ngay_Dong)` → cho phép **tiếp tục làm bài (`resumed = true`)** thay vì tạo lượt mới; nếu lượt cũ đã quá hạn thì tự động chốt `Ket_Thuc = Deadline` trước khi xét mở lượt mới.
  3. **Làm bài, Lưu đáp án tức thời & Nộp bài (`/courses/exam/workExam`, `setDapAnThi`, `setEndExam`):**
     - `WorkExamVM` **tuyệt đối không gửi** `DapAn` hay `LoiGiai` xuống trình duyệt khi đang thi; đồng hồ đếm ngược tính theo `Deadline - _clock.Now`.
     - Mỗi lần chọn đáp án, AJAX gọi `setDapAnThi` lưu ngay vào `CauTraLoi` (chấp nhận dung sai đường truyền `15 giây` sau `Deadline`; quá hạn sẽ tự chốt `Ket_Thuc = Deadline` và báo `expired = true`).
     - Khi nộp bài (`setEndExam`) hoặc hết giờ: chốt `Ket_Thuc = min(Now, Deadline)` → chấm điểm tự động thang 10 (`PhongThi.TinhDiemLanThi` = `Round(soCauDung / tongCau * 10, 2)`) và xếp loại (`XepLoaiDiem`: `≥8.5 Giỏi`, `≥7.0 Khá`, `≥5.5 Trung bình`, `<5.5 Yếu`).
  4. **Xem kết quả, Bảng điểm & Cấm thi (`/courses/exam/viewExam`, `getPointExam`, `setBanned`):**
     - Học viên xem điểm & chi tiết đáp án/lời giải của **chính mình** (chi tiết lời giải chỉ hiện khi `PhongThi.Xem_Lai == true`).
     - Chủ lớp xem bảng tổng hợp điểm toàn lớp (`getPointExam`), xem bài làm từng học viên, và bật/tắt cấm thi (`setBanned` thêm/xóa `BiCamThi` kèm `ThongBao`).
- **Chuyển đổi trạng thái (`ThoiGianLamBai` & `BiCamThi`):**
  - `Chưa thi` → *(SetWorkExam đạt 4 điều kiện)* → `Đang làm bài (Ket_Thuc = null)` → *(SetEndExam / Hết hạn)* → `Đã nộp & Đã chấm điểm (Ket_Thuc != null)`.
  - `Được thi` ↔ *(SetBanned bởi Chủ lớp)* ↔ `Bị cấm thi (BiCamThi)`.
- **Các trường hợp ngoại lệ:**
  - Giáo viên lớp khác cố xem/tạo/sửa/xóa đề, xem bảng điểm hoặc cấm thi → `403 ForbidResult`.
  - Học viên chưa tham gia lớp (hoặc chính giáo viên chủ lớp) cố truy cập `preExam` / `setWorkExam` / `workExam` / `setDapAnThi` / `setEndExam` → `403 ForbidResult`.
  - Học viên A cố xem bài làm/điểm của Học viên B (`viewExam?studentId=...`) → `403 ForbidResult`.
  - Vi phạm bất kỳ điều kiện nào trong 4 điều kiện vào thi (bị cấm, chưa mở/đã đóng, sai mật khẩu, hết lượt) → từ chối mở lượt mới, không ghi `ThoiGianLamBai`.
  - Gửi đáp án sau khi đã nộp hoặc quá hạn `Deadline + 15s` → `400 BadRequest` (`expired = true`).

### Luồng 6 — Bảng tin Lớp học, Chat SignalR & Kiểm duyệt Báo cáo / Khóa tài khoản
- **Tác nhân:** Thành viên lớp & Chủ lớp (`posts.create`, `courses.edit`, `messages.use`, `reports.create`), Quản trị viên (`users.manage`, `courses.manage`, `reports.manage`).
- **Tiền điều kiện:** Người tham gia bảng tin phải là thành viên lớp/chủ lớp/Admin và lớp ở trạng thái hoạt động; người chat/nhận thông báo đã đăng nhập; người kiểm duyệt hệ thống là Admin.
- **Các bước xử lý:**
  1. **Bảng tin & Tương tác (`/courses/post/createPost`, `setLikePost`, `createComment`, `deleteComment`, `setGhim`, `setTrangThaiPost`, `deletePost`, `getFile`):**
     - Đăng bài kèm tệp đính kèm (kiểm tra giới hạn dung lượng theo gói nâng cấp: Thường `10MB`, VIP/SVIP `50MB`, Premium `100MB`) → phát `ThongBao` tới các thành viên lớp.
     - Thả/hủy cảm xúc (`CamXuc`), bình luận (`BinhLuan`) khi cả lớp và bài đăng đều mở (`Trang_Thai = true`).
     - Chủ lớp ghim/bỏ ghim bài (`Ghim`); chủ lớp hoặc chủ bài được khóa/mở bình luận (`setTrangThaiPost`) hoặc xóa bài (`deletePost`).
  2. **Chat thời gian thực 1-1 & Thông báo (`/models/ChatHub`, `/user/mess/*`, `/user/notification/*`):**
     - Khi kết nối SignalR (`ChatHub`), hệ thống theo dõi danh sách kết nối online (`ConcurrentDictionary`) và phát sự kiện `UserOnlineStateChanged`.
     - Gửi tin nhắn: lưu bền vững vào bảng `TinNhan` qua `/user/mess/sendNewTinNhan` và đẩy tức thời tới người nhận đang online qua `ChatHub.SendToUser` (`ReceiveMessage`).
     - Khi mở hội thoại (`/user/mess/getTinNhanTuUser`) hoặc gọi `setXemTatCaTinNhan`, tự động cập nhật `TinNhan.Trang_Thai = true` (đã xem). Thông báo `ThongBao` chỉ cho phép chính chủ đánh dấu đã đọc.
  3. **Báo cáo vi phạm & Kiểm duyệt Admin (`/courses/report/createReport` → `/admin/room/Report`, `sendNoti`, `removeReport`, `LockRoom`, `/admin/user/LockUser`):**
     - Người dùng gửi tố cáo vào bảng `BaoCao` kèm `Chi_Muc` và nội dung.
     - Admin xem danh sách báo cáo, gửi thông báo phản hồi/cảnh cáo trực tiếp (`sendNoti`), khóa/mở khóa lớp vi phạm (`LockRoom` đảo `LopHoc.Trang_Thai`), khóa/mở khóa tài khoản vi phạm (`LockUser` đảo `NguoiDung.Trang_Thai` + gọi **`_permissionService.InvalidateUserCache`** để thu hồi quyền tức thì), và xóa báo cáo đã xử lý (`removeReport`).
- **Chuyển đổi trạng thái:**
  - `BaiDang.Trang_Thai`: `true (Mở bình luận)` ↔ `false (Khóa bình luận)`.
  - `TinNhan.Trang_Thai` / `ThongBao.Trang_Thai`: `false (Chưa xem)` → `true (Đã xem)`.
  - `NguoiDung.Trang_Thai` / `LopHoc.Trang_Thai`: `true (Hoạt động)` ↔ `false (Bị khóa)`.
  - `BaoCao`: `Đã gửi (lưu trong DB)` → *(Admin phản hồi + xử lý)* → `Đã xóa`.
- **Các trường hợp ngoại lệ:**
  - Người ngoài lớp cố đăng bài, bình luận, thả cảm xúc hoặc tải tệp đính kèm của lớp → `403 ForbidResult`.
  - Không phải chủ lớp cố gọi `setGhim`; không phải chủ bài/chủ lớp/Admin cố gọi `setTrangThaiPost` / `deletePost` → `403 ForbidResult`.
  - Bình luận vào bài đăng đã bị khóa (`BaiDang.Trang_Thai = false`) hoặc lớp bị khóa (`LopHoc.Trang_Thai = false`) → `400 BadRequest`, không lưu `BinhLuan`.
  - Admin cố tự khóa chính tài khoản của mình (`LockUser` với `MaNd == currentAdminId`) → `400 BadRequest`.
  - Người dùng thường cố đánh dấu đọc thông báo của người khác hoặc truy cập `/admin/*` → từ chối / `403 Forbidden`.

---

## 6. Danh sách Đặc tả các API / Endpoint Chính

### 6.1. Xác thực & Tài khoản (`AccountController` — Root)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (RBAC / Auth) |
| :--- | :---: | :--- | :--- |
| `/account/getLogin` | `GET` / `POST` | Trang đăng nhập & xác thực Email + Mật khẩu (PBKDF2 + Lazy Re-hash) | Public |
| `/account/loginWithGoogle` | `POST` | Đăng nhập / tự tạo TK Google (xác minh token phía server qua `IGoogleAuthService`) | Public |
| `/account/createAccount` | `GET` / `POST` | Đăng ký tài khoản mới (gán Học sinh `03` + mở ví `0 VNĐ`) | Public |
| `/account/ktEmail` | `GET` / `POST` | Kiểm tra Email đã tồn tại hay chưa (JSON) | Public |
| `/account/getForgotPassword` | `POST` | Tạo token 30 phút & gửi email HTML SMTP (có Dev Fallback) | Public |
| `/account/resetpassword/{token}` | `GET` | Giao diện đặt lại mật khẩu khi token còn hạn | Public |
| `/account/setResetPassword` | `POST` | Cập nhật mật khẩu PBKDF2 mới & hủy token 1 lần dùng | Public |
| `/account/accessDenied` | `GET` | Trang thông báo từ chối truy cập chuẩn **HTTP 403** | Public / Authenticated |
| `/account/changePass` | `POST` | Đổi mật khẩu tài khoản đang đăng nhập | `[Authorize]` |
| `/account/LogOut` | `GET` / `POST` | Xóa phiên Cookie Authentication | `[Authorize]` |
| `/account/Upgrade` | `GET` / `POST` | Bảng giá 3 gói nâng cấp & thanh toán trực tiếp bằng ví | `[Authorize]` |

### 6.2. Hồ sơ Cá nhân (`ProfileController` — Root)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (RBAC / Auth) |
| :--- | :---: | :--- | :--- |
| `/profile/info/{id}` | `GET` | Xem hồ sơ theo `Ma_ND`/`Bi_Danh` (ghi `XemTrang` khi xem người khác) | `[Authorize]` |
| `/profile/edit/{id}` & `/profile/setUpdate` | `GET` / `POST` | Sửa hồ sơ cá nhân (Row-Level: chỉ chính chủ, sai chủ trả `403`) | `[Authorize]` |
| `/profile/setAvt` & `/profile/setBg` | `POST` | Upload ảnh đại diện / ảnh bìa (Row-Level: chỉ chính chủ + kiểm tra định dạng ảnh) | `[Authorize]` |
| `/profile/toggleLike` | `POST` | Thả tim / bỏ tim hồ sơ người khác (chặn tự thích mình) | `[Authorize]` |
| `/profile/regisTeacher`, `getStateTeacher`, `cancelTeacher`, `viewReason` | `POST` | Trọn bộ luồng đăng ký, theo dõi, hủy, xem lý do từ chối nâng cấp Giáo viên | Chỉ Học sinh (`03`) |

### 6.3. Công khai, Lớp học & Bảng tin (`DefaultController`, `Area Courses`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (RBAC / Row-Level) |
| :--- | :---: | :--- | :--- |
| `/`, `/default/about`, `/default/courses`, `/default/events`, `/default/contact` | `GET` / `POST` | 5 trang công khai (có scroll-reveal, count-up, tìm kiếm, AJAX Load More, quà tặng chào mừng `/default/claimWelcomeGift`) | Public (quà tặng: `[Authorize]`) |
| `/courses/room`, `/courses/room/detail/{id}` | `GET` | Danh sách lớp & chi tiết lớp (Màn 15–17) | `courses.view` |
| `/courses/room/createRoom` | `POST` | Tạo lớp học mới kèm Tag & ảnh bìa | `courses.create` |
| `/courses/room/editRoom` | `GET` / `POST` | Sửa lớp học (Màn 18) | `courses.edit` + **Chủ lớp** (`403`) |
| `/courses/room/setJoinRoom`, `setLeaveRoom`, `Rating`, `getPostAndMemsOfWeek` | `POST` / `GET` | Tham gia lớp (chia 90/10), rời lớp, chấm sao, thống kê tuần | `courses.view` |
| `/courses/post/createPost`, `setLikePost`, `createComment`, `deleteComment`, `getFile` | `POST` / `GET` | Bảng tin, bình luận, cảm xúc, tải tài liệu | `posts.create` / `courses.view` + Thành viên lớp |
| `/courses/post/setGhim` | `POST` | Ghim / bỏ ghim bài viết ưu tiên | `courses.edit` + **Chủ lớp** (`403`) |
| `/courses/post/setTrangThaiPost`, `deletePost` | `POST` | Khóa/mở bình luận & xóa bài đăng | Chủ bài / Chủ lớp / Admin (`403`) |
| `/courses/report/createReport` | `POST` | Gửi báo cáo vi phạm lên Admin | `reports.create` |

### 6.4. Phòng thi Trắc nghiệm (`Area Courses / ExamController`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (RBAC / Row-Level) |
| :--- | :---: | :--- | :--- |
| `/courses/exam/List/{id}` | `GET` | Danh sách phòng thi trong lớp | `courses.view` + Thành viên/Chủ lớp/Admin (`403`) |
| `/courses/exam/Manage/{id}`, `createExam`, `editExam`, `createQuest`, `editQuest`, `getQuestEdit`, `deleteQuest`, `setBanned` | `GET` / `POST` | Quản lý đề thi, ngân hàng câu hỏi và cấm/gỡ cấm thi | `exams.manage` + **Chỉ Chủ lớp** (`403`) |
| `/courses/exam/preExam/{id}`, `ktMatKhau`, `setWorkExam`, `workExam`, `setDapAnThi`, `setEndExam` | `GET` / `POST` | Vào phòng thi (4 điều kiện), làm bài, tự lưu đáp án, nộp bài & chấm điểm | `exams.take` + **Chỉ Học viên đã tham gia lớp** (`403`) |
| `/courses/exam/viewExam` | `GET` | Xem điểm & lời giải bài làm | `grades.view` + **Chính chủ HV / Chủ lớp** (`403`) |
| `/courses/exam/getPointExam` | `GET` | Bảng tổng hợp điểm phòng thi (HTML & JSON) | `grades.edit` + **Chỉ Chủ lớp** (`403`) |

### 6.5. Ví, Thanh toán MoMo, Chat & Quản trị (`Area User`, `Area Payment`, `Area Admin`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (RBAC / Auth) |
| :--- | :---: | :--- | :--- |
| `/models/ChatHub` | `WebSocket` | SignalR Hub (`SendToUser`, `CheckOnline`, `UserOnlineStateChanged`) | `[Authorize]` |
| `/user/mess/*`, `/user/notification/*` | `GET` / `POST` | Chat 1-1 & Thông báo cá nhân | `messages.use` (Row-Level chính chủ) |
| `/user/manage/*`, `/user/vi/checkSoDu` | `GET` | Trung tâm cá nhân, bảng sao kê, biểu đồ thu/chi 12 tháng | `[Authorize]` (Row-Level chính chủ) |
| `/user/vi/ycRutTien` | `POST` | Tạo yêu cầu rút tiền & tạm trừ số dư ví | `Teacher`/`Admin` + `payments.use` |
| `/payment/momo/Pay`, `Upgrade`, `SavePay` | `GET` / `POST` | Nạp tiền / mua gói MoMo & Webhook IPN (`HMAC-SHA256`) | `payments.use` (`SavePay`: Public + verify chữ ký) |
| `/admin/user/List`, `getList`, `LockUser` | `GET` / `POST` | Quản lý người dùng & khóa/mở tài khoản | `users.manage` |
| `/admin/user/Approve`, `getApprove`, `setApprove` | `GET` / `POST` | Phê duyệt / từ chối hồ sơ Giáo viên | `users.approve` / `users.manage` |
| `/admin/user/GiveMoney`, `getGiveMoney`, `setGiveMoney` | `GET` / `POST` | Duyệt chuyển tiền / từ chối hoàn tiền rút | `payments.approve` |
| `/admin/room/List`, `getList`, `LockRoom` | `GET` / `POST` | Quản lý & khóa/mở lớp học toàn hệ thống | `courses.manage` |
| `/admin/room/Report`, `getReport`, `sendNoti`, `removeReport` | `GET` / `POST` | Xử lý báo cáo vi phạm & gửi thông báo Admin | `reports.manage` |

---

## 7. Hiện trạng Kiểm thử, Giao diện & Vận hành

- **18 Màn hình Figma Prototype (`docs/prototypes/`):** Đã triển khai đầy đủ 18 màn hình + 4 trang Admin mở rộng + 6 màn hình Phòng thi + trang Chat 1-1 (`Mess`). Toàn bộ các trang công khai hỗ trợ responsive (`navbar-toggler` `< 992px`) và hiệu ứng cuộn hiện dần + đếm số liệu tăng dần (`public-animations.js`).
- **Kiểm thử tự động (**219 tests — 100% Pass**):**
  - `DayHocTrucTuyen.Tests`: **165 Unit Tests** (xUnit + Moq 4.20.72 + EF Core InMemory), đo độ phủ bằng `XPlat Code Coverage`.
  - `DayHocTrucTuyen.IntegrationTests`: **54 Integration Tests** chạy qua `WebApplicationFactory<Program>` kiểm chứng HTTP pipeline, Swagger, Healthcheck, MoMo IPN và ma trận RBAC `200`/`302`/`400`/`401`/`403`/`404`.
  - `docs/postman/`: Bộ Postman Collection (`v2.1.0`) + Environment (`https://localhost:7062` khớp `launchSettings.json`) sẵn sàng chạy qua Collection Runner hoặc Newman CLI.
- **Tài liệu chuẩn đi kèm:**
  - Bộ quy tắc kiểm thử chuẩn: [TESTING.md](TESTING.md)
  - Bảng thiết kế Test Case ánh xạ 6 luồng nghiệp vụ: [docs/TEST_CASES.md](docs/TEST_CASES.md)
