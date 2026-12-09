# CLAUDE.md — Tài liệu Ngữ cảnh Tổng thể Dự án Dạy Học Trực Tuyến

> File này tổng hợp toàn bộ kết quả khảo sát, phân tích yêu cầu, thiết kế kiến trúc, sơ đồ ERD (28 bảng), đặc tả API và nguyên mẫu giao diện (18 màn hình Figma) từ thư mục `docs/`. Sử dụng tài liệu này làm **nguồn tham chiếu chuẩn (Single Source of Truth)** cho mọi bước thiết kế, sinh mã nguồn, kiểm thử và triển khai tiếp theo.

---

## 1. Tổng quan & Mục tiêu Hệ thống

### 1.1. Thông tin chung
- **Tên dự án:** Hệ thống Website Dạy Học Trực Tuyến (*E-Learning System tích hợp Mạng xã hội học tập*).
- **Mô hình hoạt động:** C2C / B2C — kết nối Giảng viên tự do (hoặc giảng viên nhà trường) và Học sinh / Sinh viên trên một nền tảng "All-in-one".
- **Nhóm phát triển (Nhóm 32 - Lớp 68PM2 - ĐH Xây dựng Hà Nội):** Dương Quốc Việt (`0028668`), Nguyễn Lang Thế (`0025068`), Nguyễn Như Lâm (`0016268`) — GVHD: Phạm Hữu Tùng.

### 1.2. Bài toán & Mục tiêu cốt lõi
Giải quyết tình trạng **phân mảnh công cụ** trong dạy và học trực tuyến (dùng Zalo/Messenger để trao đổi, Google Forms để thi, chuyển khoản thủ công để thu học phí) thông qua 4 mục tiêu chính:
1. **Không gian học tập & thi cử tập trung:** Tổ chức lớp học tương tự Google Classroom (bảng tin, chia sẻ tài liệu PDF/tệp đính kèm) kết hợp hệ thống phòng thi trắc nghiệm trực tuyến có mật khẩu, giới hạn lượt làm bài, đếm ngược thời gian và chấm điểm tự động.
2. **Mạng xã hội học tập thời gian thực (Real-time):** Tăng gắn kết qua bình luận, thả cảm xúc bài viết, ghim bài quan trọng, nhắn tin trực tiếp 1-1 và hiển thị trạng thái trực tuyến qua **SignalR**, kèm hệ thống thông báo cá nhân và yêu thích/ghé thăm hồ sơ.
3. **Tự động hóa tài chính & thương mại hóa khóa học:** Tích hợp **Ví điện tử nội bộ** và cổng thanh toán **MoMo** (nạp tiền tự động, mua gói nâng cấp tài khoản `Vip` / `SVip` / `Premium`, thu phí tham gia lớp tự động chia sẻ 90% doanh thu cho Giáo viên, và quy trình rút tiền/hoàn tiền minh bạch).
4. **Số hóa công tác quản trị:** Cung cấp khu vực quản trị tập trung cho Admin để kiểm duyệt nâng cấp Giáo viên, khóa/mở tài khoản & lớp học, xử lý báo cáo vi phạm và duyệt yêu cầu rút tiền.

### 1.3. Phạm vi Hệ thống (Scope)
- **Trong phạm vi (In-Scope):**
  - Xác thực tài khoản (Email/Mật khẩu, Đăng nhập nhanh Google OAuth 2.0, Quên/Đặt lại mật khẩu qua Gmail SMTP).
  - Quản lý hồ sơ cá nhân, lượt yêu thích/ghé thăm trang cá nhân, nâng cấp gói đặc quyền (`Vip`, `SVip`, `Premium`) và đăng ký xét duyệt lên Giáo viên.
  - Quản lý lớp học (tạo lớp miễn phí hoặc thu phí, gắn thẻ `Tag`, tham gia bằng mã/bí danh, thống kê tương tác tuần, đánh giá & chấm sao lớp học, gợi ý khóa học dựa trên lịch sử truy cập).
  - Quản lý bảng tin lớp học (đăng bài, đính kèm tài liệu PDF/file, ghim bài, khóa bình luận, bình luận đính kèm file, thả cảm xúc).
  - Quản lý thi cử trắc nghiệm (tạo phòng thi có giờ mở/đóng, thời lượng, mật khẩu, số lượt thi, chế độ xem lại; ngân hàng câu hỏi & lời giải; làm bài tính giờ; chấm điểm tự động; xem bảng điểm; cấm thi học viên vi phạm).
  - Trò chuyện trực tuyến 1-1 qua WebSocket (`SignalR`), thông báo hệ thống (AJAX) và gửi báo cáo vi phạm.
  - Ví điện tử nội bộ, lịch sử biến động số dư, thống kê thu/chi 12 tháng, nạp tiền/mua gói qua MoMo API & IPN Webhook, tạo và duyệt yêu cầu rút tiền.
- **Ngoài phạm vi (Out-of-Scope):**
  - **Không** triển khai tính năng Video Call / Livestream trực tiếp.
  - **Không** cấp chứng chỉ (Certificate PDF) cuối khóa.

### 1.4. Công nghệ Sử dụng (Tech Stack)

| Tầng / Hạng mục | Công nghệ & Phiên bản chuẩn |
| :--- | :--- |
| **Backend Framework** | **ASP.NET Core 9 MVC** (C#) |
| **Frontend UI** | Razor Views (`.cshtml`), HTML5, CSS3, JavaScript (AJAX/Fetch/jQuery), **Bootstrap 5** (Responsive) |
| **ORM & Database** | **Entity Framework Core 9** (`DayHocTrucTuyenContext`), **Microsoft SQL Server** (28 bảng) |
| **Real-time** | **ASP.NET Core SignalR** (`ChatHub` qua WebSocket cho chat 1-1 & trạng thái online) |
| **Authentication & Security** | Cookie Authentication, `[Authorize]`, Custom `RolesAuthorizationHandler`, mã hóa mật khẩu `MD5` |
| **Third-Party Integrations** | **Google OAuth 2.0** (`userinfo` API), **MoMo Payment API** (`captureWallet`, `HMAC-SHA256`, IPN Webhook), **Gmail SMTP** (`smtp.gmail.com:587` SSL) |
| **Testing & DevOps** | **xUnit** (Unit Testing cho Domain Entities), **Docker**, **GitHub Actions** (CI/CD), **Microsoft Azure** |

---

## 2. Phân quyền 3 Vai trò (Admin / Giáo viên / Học sinh)

Hệ thống phân loại người dùng thông qua bảng `LoaiND` (`NguoiDung.Ma_Loai`) gồm **3 vai trò chính** (cùng nhóm khách vãng lai chưa đăng nhập):

### 2.1. Chi tiết quyền hạn theo từng vai trò

1. **Khách (Public / Chưa đăng nhập):**
   - Xem các trang giới thiệu công khai (Trang chủ, Thông tin, Khóa học phổ biến `/default/courses`, Sự kiện, Liên hệ).
   - Tìm kiếm, lọc danh sách khóa học công khai.
   - Đăng ký tài khoản mới (mặc định gán vai trò **Học sinh**), đăng nhập bằng Email/Mật khẩu hoặc Google OAuth 2.0, yêu cầu đặt lại mật khẩu qua email.

2. **Học sinh / Học viên (`Student`):**
   - **Hồ sơ & Nâng cấp:** Xem/chỉnh sửa thông tin cá nhân, đổi mật khẩu, đổi ảnh đại diện & ảnh bìa; xem/thích hồ sơ người dùng khác; gửi yêu cầu đăng ký nâng cấp lên **Giáo viên** (xem trạng thái chờ duyệt, hủy yêu cầu, xem lý do bị từ chối); mua các gói đặc quyền (`Vip`, `SVip`, `Premium`).
   - **Lớp học & Bảng tin:** Tìm kiếm và tham gia lớp học (miễn phí hoặc tự động trừ tiền ví với lớp thu phí), rời lớp học, đánh giá & chấm sao lớp học (`DanhGiaLop`); đăng bài thảo luận (nếu lớp mở đăng bài), tải tài liệu đính kèm (PDF/...), thả cảm xúc và bình luận bài viết.
   - **Thi cử:** Xem danh sách phòng thi của lớp đã tham gia, nhập mật khẩu phòng thi (nếu có), làm bài trắc nghiệm đếm ngược thời gian theo số lượt cho phép (nếu không nằm trong danh sách `BiCamThi`), lưu đáp án từng câu, nộp bài nhận điểm tự động và xem lại bài làm + lời giải (nếu `PhongThi.Xem_Lai` cho phép).
   - **Tương tác & Ví:** Nhắn tin thời gian thực 1-1 qua SignalR, nhận/đọc thông báo, gửi báo cáo vi phạm (`BaoCao`); nạp tiền vào ví qua MoMo, kiểm tra số dư và xem lịch sử giao dịch / biểu đồ thu chi theo tháng.

3. **Giáo viên (`Teacher` — Người dùng đã được Admin phê duyệt nâng cấp):**
   - Kế thừa các quyền cơ bản của tài khoản đã đăng nhập (hồ sơ, chat SignalR, thông báo, ví điện tử, mua gói nâng cấp, tham gia lớp khác).
   - **Quản lý Lớp học (Chủ lớp):** Tạo lớp học mới (thiết lập tên lớp, bí danh, ảnh bìa, mô tả, học phí `Gia_Tien`, gắn thẻ `Tag`), chỉnh sửa thông tin lớp, theo dõi danh sách học viên và thống kê bài đăng/thành viên mới trong tuần.
   - **Quản lý Nội dung Lớp học:** Đăng bài giảng và tải lên tài liệu học tập (PDF/...), **ghim / bỏ ghim** bài viết quan trọng lên đầu lớp (`Ghim`), khóa/mở khóa hoặc xóa bài đăng trong lớp mình quản lý.
   - **Quản lý Thi cử:** Tạo và chỉnh sửa phòng thi (`PhongThi`), biên soạn bộ câu hỏi - đáp án - lời giải (`CauHoiThi`), theo dõi bảng điểm tất cả học viên dự thi, **cấm thi / gỡ cấm thi** học viên vi phạm kèm lý do (`BiCamThi`).
   - **Doanh thu & Rút tiền:** Nhận **90%** học phí vào ví nội bộ mỗi khi học viên đăng ký lớp có phí của mình; tạo yêu cầu rút tiền doanh thu về tài khoản MoMo/Ngân hàng (`YeuCauThanhToan`) chờ Admin duyệt.

4. **Quản trị viên (`Admin`):**
   - Quyền cao nhất vận hành toàn hệ thống (truy cập Area `Admin` và kế thừa quyền tạo/quản lý lớp học, phòng thi):
   - **Quản lý Người dùng:** Xem, tìm kiếm, sắp xếp, phân trang toàn bộ người dùng; khóa / mở khóa tài khoản vi phạm.
   - **Phê duyệt Giáo viên:** Xem danh sách yêu cầu nâng cấp từ Học sinh lên Giáo viên (`PheDuyet`), chấp thuận (đổi `Ma_Loai` sang Giáo viên) hoặc từ chối kèm lý do ghi chú.
   - **Quản lý Lớp học & Kiểm duyệt Nội dung:** Xem toàn bộ lớp học trên hệ thống, khóa / mở khóa lớp học vi phạm; quản lý/gỡ bài đăng vi phạm; tiếp nhận danh sách báo cáo vi phạm (`BaoCao`), gửi thông báo cảnh cáo/phản hồi trực tiếp tới người dùng và xóa báo cáo đã xử lý.
   - **Quản lý Tài chính & Duyệt Rút tiền:** Theo dõi giao dịch hệ thống, xử lý danh sách yêu cầu rút tiền (`GiveMoney`): xác nhận đã chuyển tiền hoặc từ chối yêu cầu (hệ thống tự động hoàn trả số dư về ví người dùng và gửi thông báo).

### 2.2. Bảng Ma trận Phân quyền Tổng hợp (19 Use Cases & Nghiệp vụ)

| Mã UC | Chức năng / Nghiệp vụ | Học sinh | Giáo viên | Admin |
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

## 3. Kiến trúc ASP.NET Core 9 MVC & Tổ chức 4 Area

### 3.1. Sơ đồ Kiến trúc Tổng thể

Hệ thống áp dụng kiến trúc **Monolithic phân tầng (N-Tier kết hợp MVC)** trên nền **ASP.NET Core 9**, vận hành như một đơn vị triển khai thống nhất (hỗ trợ đóng gói Docker & deploy lên Azure):

```mermaid
flowchart TD
    subgraph Client["1. Tầng Client - Presentation Layer"]
        Browser["Trình duyệt Web (Responsive)<br/>HTML5, CSS3, JavaScript, Bootstrap 5, Razor Views"]
    end

    subgraph App["2. Tầng Ứng dụng - Application Layer (ASP.NET Core 9 MVC)"]
        Controllers["Controllers (Root + 4 Areas: Admin, Courses, Payment, User) & ChatHub<br/>Cookie Auth, [Authorize], RolesAuthorizationHandler<br/>Điều phối HTTP/AJAX (View/JSON) & WebSocket (SignalR)"]
        Entities["Models / Domain Entities (28 Partial Classes)<br/>Chứa phương thức nghiệp vụ: tính điểm thi, kiểm tra gói nâng cấp,<br/>mã hóa MD5, tính/nhóm giá lớp học, chuẩn hóa đáp án (98 Unit Tests xUnit)"]
        DbContext["Entity Framework Core 9 - DayHocTrucTuyenContext (ORM)<br/>Ánh xạ đối tượng - quan hệ, truy vấn & cập nhật dữ liệu bằng LINQ"]
    end

    subgraph Data["3. Tầng Dữ liệu - Data Access Layer"]
        SQL[("Microsoft SQL Server<br/>28 Bảng dữ liệu (PK, FK, Referential Integrity)")]
    end

    subgraph ThirdParty["4. Dịch vụ Bên thứ ba - Third-Party Services"]
        Google["Google OAuth 2.0<br/>access_token → userinfo API"]
        MoMo["Cổng thanh toán MoMo<br/>REST API (captureWallet, HMAC-SHA256)<br/>Webhook IPN (/payment/momo/savepay)"]
        SMTP["SMTP Server (Gmail)<br/>smtp.gmail.com:587 (SSL)<br/>Email link đặt lại mật khẩu (30 phút)"]
    end

    Browser <-->|"HTTP/HTTPS, AJAX, WebSocket (SignalR)"| Controllers
    Controllers <-->|"Gọi phương thức nghiệp vụ"| Entities
    Controllers <-->|"LINQ"| DbContext
    Entities <-->|"LINQ"| DbContext
    DbContext <-->|"SQL Queries / Transactions"| SQL
    Controllers <--> Google
    Controllers <--> MoMo
    Controllers --> SMTP
```

### 3.2. Phân chia Module theo Root & 4 Area (`Admin`, `Courses`, `Payment`, `User`)

Dự án chia tầng điều khiển và giao diện thành **các Controller gốc (Root)** cho luồng công khai/xác thực/hồ sơ và **4 Area chuyên biệt** theo đúng định tuyến URL của hệ thống:

```text
DayHocTrucTuyen/
├── Areas/
│   ├── Admin/                          # [Area("Admin")] — Quản trị toàn hệ thống (Chỉ Role Admin)
│   │   ├── Controllers/
│   │   │   ├── UserController.cs       # QL người dùng, khóa/mở TK, duyệt Giáo viên, duyệt rút tiền
│   │   │   └── RoomController.cs       # QL lớp học toàn hệ thống, khóa/mở lớp, xử lý báo cáo & gửi thông báo
│   │   └── Views/
│   │       ├── User/                   # List, Approve, GiveMoney
│   │       └── Room/                   # List, Report
│   │
│   ├── Courses/                        # [Area("Courses")] — Không gian Lớp học, Bảng tin, Thi cử & Báo cáo
│   │   ├── Controllers/
│   │   │   ├── RoomController.cs       # Chi tiết lớp, tạo/sửa lớp, tham gia/rời lớp, đánh giá sao, thống kê tuần
│   │   │   ├── PostController.cs       # Đăng bài + đính kèm PDF, like, bình luận, ghim bài, khóa/xóa bài, tải file
│   │   │   ├── ExamController.cs       # QL phòng thi & câu hỏi, vào thi, lưu đáp án, nộp bài, xem lại, bảng điểm, cấm thi
│   │   │   └── ReportController.cs     # Gửi báo cáo vi phạm (bài viết/lớp học/người dùng) lên Admin
│   │   └── Views/
│   │       ├── Room/
│   │       ├── Post/
│   │       └── Exam/
│   │
│   ├── Payment/                        # [Area("Payment")] — Tích hợp Cổng thanh toán trực tuyến
│   │   ├── Controllers/
│   │   │   └── MomoController.cs       # Khởi tạo giao dịch nạp ví (Pay), mua gói nâng cấp (Upgrade), nhận IPN (SavePay)
│   │   └── Views/
│   │       └── Momo/
│   │
│   └── User/                           # [Area("User")] — Trung tâm cá nhân, Ví nội bộ, Tin nhắn & Thông báo
│       ├── Controllers/
│       │   ├── ManageController.cs     # Dashboard cá nhân, bảng lịch sử giao dịch, biểu đồ thu/chi 12 tháng
│       │   ├── ViController.cs         # Kiểm tra số dư ví, tạo yêu cầu rút tiền (Giáo viên)
│       │   ├── MessController.cs       # API lịch sử tin nhắn phân đoạn, gửi tin nhắn, đếm/đánh dấu tin chưa xem
│       │   └── NotificationController.cs # Danh sách thông báo cá nhân, đánh dấu đã đọc từng tin / tất cả
│       └── Views/
│           ├── Manage/
│           ├── Mess/
│           └── Notification/
│
├── Controllers/                        # Root Controllers (Không thuộc Area)
│   ├── DefaultController.cs            # Trang chủ, Thông tin, Khóa học (/default/courses), Sự kiện, Liên hệ
│   ├── AccountController.cs            # Đăng nhập, Đăng ký, Google Login, Quên/Reset/Đổi mật khẩu, Xem gói Upgrade
│   └── ProfileController.cs            # Trang hồ sơ (/profile/info/{id}), sửa thông tin, đổi Avt/BG, ĐK làm Giáo viên
│
├── Models/
│   ├── Entities/                       # 28 lớp thực thể (partial class) ánh xạ 1-1 với 28 bảng SQL Server + Domain logic
│   ├── DayHocTrucTuyenContext.cs       # EF Core 9 DbContext quản lý 28 DbSet & Fluent API constraints
│   └── ChatHub.cs                      # SignalR Hub định tuyến tại /models/ChatHub (SendToUser, CheckOnline)
│
├── CustomAuthorization/                # RolesAuthorizationHandler & cấu hình Cookie Authentication
├── Views/                              # Razor Views cho Default, Account, Profile và Shared Layouts (_Layout...)
└── wwwroot/                            # Tài nguyên tĩnh (Bootstrap 5, CSS, JS, file đính kèm bài đăng, ảnh đại diện/bìa)
```

### 3.3. Thiết kế Domain Model & Tích hợp Dịch vụ
- **Rich Domain Entities (`partial class`):** Thay vì viết toàn bộ logic rải rác, các lớp Entity đảm nhiệm luôn các phương thức nghiệp vụ cốt lõi (đã được kiểm chứng bằng bộ **98 Unit Tests với xUnit**):
  - `NguoiDung`: Mã hóa mật khẩu `MD5`, kiểm tra gói nâng cấp (`TrangThaiNangCap` + `GoiNangCap.Hieu_Luc`) còn hiệu lực hay không.
  - `LopHoc`: Tính toán học phí, định dạng hiển thị giá và phân nhóm mức giá lớp học.
  - `PhongThi`: Tính điểm bài thi dựa trên số câu trả lời đúng và xác định điểm cao nhất trong các lượt thi của học viên.
  - `CauHoiThi`: Chuẩn hóa chuỗi đáp án để đối chiếu chính xác khi chấm tự động.
- **SignalR Real-time (`ChatHub` tại `/models/ChatHub`):**
  - Duy trì kết nối WebSocket khi người dùng đăng nhập; cung cấp phương thức `SendToUser` (đẩy tin nhắn tức thời tới người nhận) và `CheckOnline` (kiểm tra trạng thái trực tuyến). Riêng thông báo hệ thống (`ThongBao`) được truy xuất qua AJAX.
- **Tích hợp Bên thứ ba:**
  - **Google OAuth 2.0:** Trình duyệt xác thực Google nhận `access_token`, gọi Google `userinfo` API lấy `email`, `name`, `picture` rồi POST về `/account/loginWithGoogle` để tự động tạo tài khoản (nếu lần đầu) hoặc cấp phiên Cookie.
  - **MoMo API:** Server tạo yêu cầu `captureWallet` ký bằng `HMAC-SHA256`, chuyển hướng người dùng sang `payUrl` của MoMo; kết quả thanh toán được MoMo gọi ngược về Webhook IPN `/payment/momo/SavePay` để cộng số dư ví hoặc kích hoạt gói nâng cấp.
  - **Gmail SMTP:** Kết nối `smtp.gmail.com:587` (SSL) gửi email HTML chứa liên kết `/account/resetpassword/{token}` có thời hạn **30 phút**.

---

## 4. Cấu trúc Cơ sở dữ liệu (28 Bảng SQL Server — Theo ERD `crowfoot.png`)

Cơ sở dữ liệu trên **Microsoft SQL Server** gồm chính xác **28 bảng**, chia thành **6 nhóm nghiệp vụ**, đảm bảo toàn vẹn tham chiếu (`PK`, `FK`).

### Nhóm A — Người dùng, Phân quyền & Hồ sơ cá nhân (7 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **1** | `LoaiND` | `Ma_Loai` | — | `Ten_Loai` | Phân loại 3 vai trò: Quản trị viên (Admin), Giáo viên, Học sinh. |
| **2** | `NguoiDung` | `Ma_ND` | `Ma_Loai` → `LoaiND(Ma_Loai)` | `Ho_Lot`, `Ten`, `Ngay_Sinh`, `Gioi_Tinh`, `SDT`, `Email`, `Mat_Khau`, `Img_Avt`, `Img_BG`, `Trang_Thai`, `Mo_Ta`, `Ngay_Tao`, `Bi_Danh` | Thông tin tài khoản người dùng. `Ma_ND` định dạng `U000001`...; `Mat_Khau` băm MD5; `Trang_Thai` quản lý hoạt động/bị khóa. |
| **3** | `PheDuyet` | `Ma_ND` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Ngay_Dang_Ky`, `Trang_Thai`, `Ghi_Chu` | Hồ sơ chờ Admin xét duyệt nâng cấp từ Học sinh lên Giáo viên (quan hệ 1–0..1 với `NguoiDung`; `Ghi_Chu` lưu lý do từ chối). |
| **4** | `GoiNangCap` | `Ma_Goi` | — | `Ten_Goi`, `Gia_Tien`, `Hieu_Luc`, `Mo_Ta` | Danh mục gói đặc quyền: `Vip` (10.000đ / 1 tháng), `SVip` (30.000đ / 6 tháng), `Premium` (50.000đ / 1 năm). |
| **5** | `TrangThaiNangCap` | `Ma_ND` | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Goi` → `GoiNangCap(Ma_Goi)` | `Ngay_Dang_Ky` | Ghi nhận gói nâng cấp hiện tại của người dùng và thời điểm đăng ký để tính hạn sử dụng. |
| **6** | `ThichTrang` | `Ma_YT` | `Nguoi_Dung` → `NguoiDung(Ma_ND)`<br/>`Nguoi_Thich` → `NguoiDung(Ma_ND)` | `Thoi_Gian` | Lượt yêu thích trang cá nhân (`Nguoi_Thich` thả tim trang hồ sơ của `Nguoi_Dung`). |
| **7** | `XemTrang` | `Ma_XT` | `Nguoi_Xem` → `NguoiDung(Ma_ND)` | `Thoi_Gian`, `Nguoi_Dung` | Lịch sử ghé thăm trang hồ sơ cá nhân (`Nguoi_Xem` truy cập hồ sơ của `Nguoi_Dung`). |

### Nhóm B — Lớp học, Thẻ chủ đề & Đánh giá (6 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **8** | `Tag` | `Ma_Tag` | — | `Ten_Tag` | Danh mục thẻ chủ đề khóa học (VD: `PHP`, `Lập Trình .Net`, `Tiếng Anh`, `Trí Tuệ Nhân Tạo`...). |
| **9** | `LopHoc` | `Ma_Lop` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Ngay_Tao`, `Ten_Lop`, `Bi_Danh`, `Gia_Tien`, `Mo_Ta`, `Trang_Thai`, `Img_Bia` | Thông tin lớp học do Giáo viên (`Ma_ND`) tạo. `Bi_Danh` dạng mã `xxx-xxx-xxx` (VD: `ets-mcd-epp`); `Gia_Tien = 0` là miễn phí. |
| **10** | `LopThuocTag` | `Id` | `Ma_Tag` → `Tag(Ma_Tag)`<br/>`Ma_Lop` → `LopHoc(Ma_Lop)` | — | Bảng trung gian N–N gắn nhiều thẻ chủ đề cho một lớp học. |
| **11** | `HocSinhThuocLop` | `(Ma_ND, Ma_Lop)` | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Lop` → `LopHoc(Ma_Lop)` | `Ngay_Tham_Gia` | Danh sách học viên đã ghi danh vào lớp học (quản lý sĩ số & quyền xem nội dung lớp). |
| **12** | `DanhGiaLop` | `Ma_DG` *(kèm khóa/chỉ mục `Thoi_Gian`)* | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Lop` → `LopHoc(Ma_Lop)` | `Thoi_Gian`, `Muc_Do`, `Ghi_Chu` | Đánh giá chất lượng lớp học của thành viên (`Muc_Do`: điểm sao, `Ghi_Chu`: nhận xét chi tiết). |
| **13** | `LichSuTruyCap` | `Thoi_Gian` *(kèm `Ma_ND`, `Ma_Lop`)* | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Lop` → `LopHoc(Ma_Lop)` | — | Ghi vết lượt click/truy cập lớp học để thống kê độ phổ biến và cá nhân hóa gợi ý khóa học. |

### Nhóm C — Bảng tin Lớp học & Tương tác Bài viết (4 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **14** | `BaiDang` | `Ma_Bai` | `Ma_Lop` → `LopHoc(Ma_Lop)`<br/>`Ma_ND` → `NguoiDung(Ma_ND)` | `Thoi_Gian`, `Noi_Dung`, `Dinh_Kem`, `Trang_Thai` | Bài viết trên bảng tin lớp học; `Dinh_Kem` lưu tệp tài liệu chia sẻ (PDF/...); `Trang_Thai` mở/khóa tương tác. |
| **15** | `Ghim` | `Ma_Bai` | `Ma_Bai` → `BaiDang(Ma_Bai)` | `Thoi_Gian` | Đánh dấu bài đăng được Giáo viên ghim ưu tiên trong mục "Quan trọng" của lớp (quan hệ 1–0..1 với `BaiDang`). |
| **16** | `BinhLuan` | `(Ma_Bai, Ma_ND, Thoi_Gian)` | `Ma_Bai` → `BaiDang(Ma_Bai)`<br/>`Ma_ND` → `NguoiDung(Ma_ND)` | `Noi_Dung`, `Dinh_Kem` | Bình luận trao đổi dưới bài đăng, hỗ trợ đính kèm tệp (`Dinh_Kem`). |
| **17** | `CamXuc` | `(Ma_ND, Ma_Bai)` | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Bai` → `BaiDang(Ma_Bai)` | `Thoi_Gian` | Ghi nhận lượt thả cảm xúc (Like/Tim) của người dùng trên mỗi bài đăng (mỗi người tối đa 1 cảm xúc/bài). |

### Nhóm D — Thi cử Trắc nghiệm Trực tuyến (5 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **18** | `PhongThi` | `Ma_Phong` | `Ma_Lop` → `LopHoc(Ma_Lop)` | `Ten_Phong`, `Ngay_Tao`, `Mat_Khau`, `Ngay_Mo`, `Ngay_Dong`, `Luot_Thi`, `Xem_Lai`, `Thoi_Luong` | Cấu hình phòng thi của lớp: khung giờ mở/đóng, mật khẩu vào phòng (nếu có), số lượt thi tối đa, thời lượng phút, cờ cho phép xem lại bài. |
| **19** | `CauHoiThi` | `(STT, Ma_Phong)` | `Ma_Phong` → `PhongThi(Ma_Phong)` | `Cau_Hoi`, `Loi_Giai`, `Dap_An` | Bộ câu hỏi trắc nghiệm thuộc phòng thi theo thứ tự `STT`, lưu nội dung câu hỏi/phương án, đáp án đúng và lời giải chi tiết. |
| **20** | `ThoiGianLamBai` | `(Ma_ND, Ma_Phong, Lan_Thu)` | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Phong` → `PhongThi(Ma_Phong)` | `Bat_Dau`, `Ket_Thuc` | Giám sát mốc thời gian bắt đầu và kết thúc/nộp bài của học viên ở từng lượt thi (`Lan_Thu`). |
| **21** | `CauTraLoi` | `(STT, Ma_Phong, Ma_ND, Lan_Thu)` | `(STT, Ma_Phong)` → `CauHoiThi`<br/>`Ma_ND` → `NguoiDung(Ma_ND)` | `Dap_An` | Lưu phương án trả lời của học viên cho từng câu `STT` ở lượt thi `Lan_Thu` để tính điểm tự động và xem lại. |
| **22** | `BiCamThi` | `(Ma_ND, Ma_Phong)` | `Ma_ND` → `NguoiDung(Ma_ND)`<br/>`Ma_Phong` → `PhongThi(Ma_Phong)` | `Ly_Do` | Danh sách học viên bị Giáo viên cấm tham gia phòng thi cụ thể kèm lý do vi phạm. |

### Nhóm E — Ví Điện tử & Giao dịch Tài chính (3 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **23** | `ViNguoiDung` | `Ma_ND` | `Ma_ND` → `NguoiDung(Ma_ND)` | `So_Du`, `Ngay_Mo`, `Trang_Thai` | Ví điện tử nội bộ (quan hệ 1–1 với `NguoiDung`), lưu số dư hiện hành (VNĐ) và trạng thái ví. |
| **24** | `LichSuGiaoDich` | `(Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Thu_Vao`, `So_Tien`, `So_Du`, `Ghi_Chu` | Sao kê mọi biến động số dư ví (`Thu_Vao`: thu tiền vào hay chi tiền ra, `So_Du`: số dư sau giao dịch). |
| **25** | `YeuCauThanhToan` | `(Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Loai_Thanh_Toan`, `So_Tai_Khoan`, `So_Tien`, `Trang_Thai`, `Ghi_Chu` | Yêu cầu rút tiền doanh thu (VD: về MoMo/Ngân hàng) chờ Admin xét duyệt chuyển khoản hoặc từ chối hoàn tiền. |

### Nhóm F — Tin nhắn, Thông báo & Báo cáo Vi phạm (3 bảng)

| STT | Tên bảng | Khóa chính (`PK`) | Khóa ngoại (`FK`) | Các cột còn lại | Ý nghĩa & Quy ước dữ liệu |
| :-: | :--- | :--- | :--- | :--- | :--- |
| **26** | `TinNhan` | `ID` | `Nguoi_Gui` → `NguoiDung(Ma_ND)`<br/>`Nguoi_Nhan` → `NguoiDung(Ma_ND)` | `Thoi_Gian`, `Noi_Dung`, `Trang_Thai` | Lưu trữ tin nhắn chat 1-1 giữa hai người dùng, đồng bộ với `ChatHub` (SignalR) và trạng thái đã xem. |
| **27** | `ThongBao` | `(Ma_TB, Ma_ND, Thoi_Gian)` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Loai_TB`, `Tieu_De`, `Noi_Dung`, `Trang_Thai`, `Lien_Ket` | Thông báo cá nhân (bài đăng mới, bài thi mới, kết quả duyệt rút tiền/giáo viên, cảnh báo từ Admin) kèm URL điều hướng. |
| **28** | `BaoCao` | `Ma_Bao_Cao` | `Ma_ND` → `NguoiDung(Ma_ND)` | `Thoi_Gian`, `Chi_Muc`, `Noi_Dung`, `Ghi_Chu` | Báo cáo tố cáo vi phạm từ người dùng gửi lên Admin (`Chi_Muc` trỏ tới đối tượng/đường dẫn vi phạm). |

---

## 5. Danh sách Đặc tả các API / Endpoint Chính

Các endpoint theo mô hình ASP.NET Core MVC kết hợp AJAX (trả về Razor `View` hoặc `JSON`) và WebSocket (`SignalR`):

### 5.1. Xác thực & Tài khoản (`AccountController` — Root)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/account/getLogin` | `GET` / `POST` | Trang đăng nhập & xử lý xác thực bằng Email + Mật khẩu (MD5) | Public |
| `/account/loginWithGoogle` | `GET` / `POST` | Đăng nhập / tự động đăng ký bằng tài khoản Google (nhận email, họ tên, ảnh đại diện) | Public |
| `/account/createAccount` | `GET` / `POST` | Trang đăng ký & tạo tài khoản mới (mặc định gán vai trò Học sinh + mở ví) | Public |
| `/account/ktEmail` | `GET` / `POST` | Kiểm tra Email đã tồn tại trên hệ thống hay chưa (AJAX validation) | Public |
| `/account/getForgotPassword` | `POST` | Tạo token (hiệu lực 30 phút) và gửi email HTML liên kết đặt lại mật khẩu qua SMTP | Public |
| `/account/resetpassword/{token}` | `GET` | Hiển thị trang đặt lại mật khẩu khi token hợp lệ & còn hạn | Public |
| `/account/setResetPassword` | `POST` | Lưu mật khẩu mới từ luồng khôi phục mật khẩu | Public |
| `/account/changePass` | `POST` | Đổi mật khẩu khi người dùng đang đăng nhập | Đăng nhập (Mọi vai trò) |
| `/account/LogOut` | `GET` / `POST` | Xóa phiên Cookie Authentication và đăng xuất | Đăng nhập (Mọi vai trò) |
| `/account/Upgrade` | `GET` | Hiển thị bảng giá & đặc quyền các gói nâng cấp tài khoản (`Vip`, `SVip`, `Premium`) | Đăng nhập (Mọi vai trò) |

### 5.2. Hồ sơ Cá nhân (`ProfileController` — Root)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/profile/info/{id}` | `GET` | Xem trang hồ sơ người dùng theo `Ma_ND` hoặc `Bi_Danh` (ghi nhận lượt ghé thăm `XemTrang`) | Đăng nhập (Mọi vai trò) |
| `/profile/setUpdate` | `POST` | Cập nhật thông tin cá nhân (họ lót, tên, ngày sinh, giới tính, SĐT, bí danh, mô tả) | Đăng nhập (Mọi vai trò) |
| `/profile/setAvt` | `GET` / `POST` | Tải lên và cập nhật ảnh đại diện (`Img_Avt`) | Đăng nhập (Mọi vai trò) |
| `/profile/setBg` | `GET` / `POST` | Tải lên và cập nhật ảnh bìa hồ sơ (`Img_BG`) | Đăng nhập (Mọi vai trò) |
| `/profile/regisTeacher` | `POST` | Gửi yêu cầu đăng ký nâng cấp lên vai trò Giáo viên (tạo/cập nhật `PheDuyet`) | Học sinh |
| `/profile/getStateTeacher` | `POST` | Kiểm tra trạng thái hồ sơ xét duyệt Giáo viên hiện tại | Học sinh |
| `/profile/cancelTeacher` | `POST` | Hủy yêu cầu đăng ký nâng cấp Giáo viên đang chờ duyệt | Học sinh |
| `/profile/viewReason` | `POST` | Xem lý do bị Admin từ chối nâng cấp Giáo viên (`PheDuyet.Ghi_Chu`) | Học sinh |

### 5.3. Lớp học (`DefaultController` — Root & `Area Courses / RoomController`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/default/courses` | `GET` / `POST` | Danh sách lớp học công khai: tìm kiếm, phân trang, gợi ý theo lịch sử tương tác (trả JSON khi truyền `offset`, `limit`) | Public |
| `/courses/room/detail/{id}` | `GET` | Xem không gian chi tiết lớp học (bảng tin, tài liệu, bài ghim, thành viên, phòng thi; kiểm tra tư cách thành viên) | Đăng nhập (Mọi vai trò) |
| `/courses/room/createRoom` | `POST` | Tạo lớp học mới (tên lớp, bí danh, học phí, mô tả, ảnh bìa, danh sách `Tag`) | Admin, Giáo viên |
| `/courses/room/editRoom` | `POST` | Cập nhật thông tin cấu hình lớp học (chỉ Giáo viên chủ lớp) | Admin, Giáo viên |
| `/courses/room/setJoinRoom` | `POST` | Tham gia lớp học (nếu lớp có phí: trừ 100% học phí từ ví học viên, cộng **90%** vào ví Giáo viên chủ lớp) | Đăng nhập (Mọi vai trò) |
| `/courses/room/setLeaveRoom` | `POST` | Rời khỏi lớp học đã tham gia (`HocSinhThuocLop`) | Đăng nhập (Mọi vai trò) |
| `/courses/room/Rating` | `POST` | Gửi chấm sao và nhận xét đánh giá lớp học (`DanhGiaLop`) | Đăng nhập (Mọi vai trò) |
| `/courses/room/getPostAndMemsOfWeek` | `GET` | Thống kê số lượng bài đăng và thành viên mới tham gia lớp trong tuần | Đăng nhập (Mọi vai trò) |

### 5.4. Bài đăng & Tương tác Bảng tin (`Area Courses / PostController`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/courses/post/createPost` | `POST` | Tạo bài đăng mới kèm tải lên tệp đính kèm (PDF/...) và phát `ThongBao` cho toàn bộ thành viên lớp | Đăng nhập (Thành viên lớp) |
| `/courses/post/setLikePost` | `POST` | Thả cảm xúc hoặc hủy cảm xúc trên bài đăng (`CamXuc`) | Đăng nhập (Mọi vai trò) |
| `/courses/post/createComment` | `POST` | Gửi bình luận (hỗ trợ đính kèm tệp) vào bài đăng (`BinhLuan`) | Đăng nhập (Mọi vai trò) |
| `/courses/post/deleteComment` | `GET` / `POST` | Xóa bình luận của chính người dùng | Đăng nhập (Mọi vai trò) |
| `/courses/post/setGhim` | `POST` | Ghim hoặc bỏ ghim bài viết ưu tiên trong lớp (`Ghim`) | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/post/setTrangThaiPost` | `POST` | Khóa hoặc mở khóa tương tác bài đăng | Đăng nhập (Chủ lớp / Chủ bài) |
| `/courses/post/deletePost` | `POST` | Xóa bài đăng khỏi bảng tin lớp học | Đăng nhập (Chủ lớp / Chủ bài) |
| `/courses/post/getFile` | `GET` | Tải xuống tệp tài liệu đính kèm của bài đăng / bình luận | Đăng nhập (Mọi vai trò) |

### 5.5. Phòng thi Trắc nghiệm (`Area Courses / ExamController`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/courses/exam/List/{id}` | `GET` | Xem danh sách các phòng thi thuộc lớp học | Admin, Giáo viên |
| `/courses/exam/Manage/{id}` | `GET` | Trang quản lý chi tiết cấu hình phòng thi và danh sách câu hỏi | Admin, Giáo viên |
| `/courses/exam/createExam` | `POST` | Tạo mới phòng thi trong lớp (`PhongThi`) | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/editExam` | `POST` | Chỉnh sửa thông tin, thời gian, mật khẩu, số lượt thi, chế độ xem lại của phòng thi | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/createQuest` | `POST` | Thêm câu hỏi trắc nghiệm, đáp án và lời giải vào phòng thi (`CauHoiThi`) | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/editQuest` | `POST` | Cập nhật nội dung câu hỏi, đáp án và lời giải | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/getQuestEdit` | `POST` | Truy xuất dữ liệu chi tiết một câu hỏi để nạp lên biểu mẫu chỉnh sửa | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/preExam/{id}` | `GET` | Trang chờ / xác nhận quy chế trước khi bắt đầu làm bài thi (dành cho thành viên lớp) | Đăng nhập (Mọi vai trò) |
| `/courses/exam/ktMatKhau` | `POST` | Kiểm tra phòng thi có yêu cầu mật khẩu hay xác thực mật khẩu phòng thi | Đăng nhập (Mọi vai trò) |
| `/courses/exam/setWorkExam` | `POST` | Khởi tạo lượt thi mới (`ThoiGianLamBai`): kiểm tra mật khẩu, trạng thái `BiCamThi` và số lượt thi còn lại | Đăng nhập (Học sinh) |
| `/courses/exam/workExam` | `GET` | Giao diện làm bài thi trắc nghiệm có đồng hồ đếm ngược thời gian | Đăng nhập (Học sinh) |
| `/courses/exam/setDapAnThi` | `POST` | Lưu tức thời đáp án học viên chọn cho từng câu hỏi (`CauTraLoi`) | Đăng nhập (Học sinh) |
| `/courses/exam/setEndExam` | `POST` | Kết thúc / nộp bài thi, chốt `Ket_Thuc` và tính điểm tự động từ các đáp án đã lưu | Đăng nhập (Học sinh) |
| `/courses/exam/viewExam` | `GET` | Xem lại chi tiết bài làm, đáp án đúng và lời giải (nếu phòng thi bật `Xem_Lai`) | Đăng nhập (Học sinh) |
| `/courses/exam/getPointExam` | `GET` | Xuất bảng tổng hợp điểm thi của tất cả học viên trong phòng thi | Đăng nhập (Giao diện: Chủ lớp) |
| `/courses/exam/setBanned` | `POST` | Cấm thi hoặc gỡ lệnh cấm thi đối với học viên vi phạm (`BiCamThi`) | Đăng nhập (Giao diện: Chủ lớp) |

### 5.6. Tin nhắn Real-time, Thông báo & Báo cáo (`ChatHub`, `Area User`, `Area Courses`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/models/ChatHub` | `WebSocket` | SignalR Hub xử lý đẩy tin nhắn trực tiếp (`SendToUser`) và kiểm tra online (`CheckOnline`) | Đăng nhập (Mọi vai trò) |
| `/user/mess/getTinNhanTuUser` | `POST` | Tải lịch sử đoạn hội thoại 1-1 với người dùng khác (hỗ trợ phân đoạn/lazy load) | Đăng nhập (Mọi vai trò) |
| `/user/mess/sendNewTinNhan` | `POST` | Lưu tin nhắn mới vào CSDL (`TinNhan`) | Đăng nhập (Mọi vai trò) |
| `/user/mess/getAllTinChuaXem` | `GET` / `POST` | Đếm / lấy danh sách các tin nhắn chưa đọc | Đăng nhập (Mọi vai trò) |
| `/user/mess/setXemTatCaTinNhan` | `GET` / `POST` | Đánh dấu tất cả tin nhắn là đã xem | Đăng nhập (Mọi vai trò) |
| `/user/notification/Detail` | `GET` | Trang danh sách toàn bộ thông báo cá nhân (`ThongBao`) | Đăng nhập (Mọi vai trò) |
| `/user/notification/setDaXemThongBao` | `POST` | Đánh dấu đã đọc một thông báo cụ thể | Đăng nhập (Mọi vai trò) |
| `/user/notification/setXemTatCaThongBao` | `POST` | Đánh dấu đã đọc toàn bộ thông báo của người dùng | Đăng nhập (Mọi vai trò) |
| `/courses/report/createReport` | `POST` | Gửi báo cáo tố cáo vi phạm (`BaoCao`) lên Admin | Đăng nhập (Mọi vai trò) |

### 5.7. Ví Điện tử & Thanh toán MoMo (`Area User` & `Area Payment`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/user/manage/Index` | `GET` | Trang Trung tâm cá nhân: tổng quan số dư ví, biểu đồ thống kê & bảng lịch sử giao dịch | Đăng nhập (Mọi vai trò) |
| `/user/manage/getTransHisTable` | `GET` | API dữ liệu bảng lịch sử nạp/rút và biến động số dư có tìm kiếm, phân trang | Đăng nhập (Mọi vai trò) |
| `/user/manage/getTransHisOfYear` | `GET` | Dữ liệu thống kê tổng thu / tổng chi theo 12 tháng trong năm (vẽ biểu đồ ECharts) | Đăng nhập (Mọi vai trò) |
| `/user/vi/checkSoDu` | `GET` | Kiểm tra nhanh số dư khả dụng trong `ViNguoiDung` | Đăng nhập (Mọi vai trò) |
| `/user/vi/ycRutTien` | `POST` | Tạo yêu cầu rút tiền (`YeuCauThanhToan`): trừ ngay số dư ví và chuyển sang trạng thái chờ Admin duyệt | Đăng nhập (Giao diện: Giáo viên) |
| `/payment/momo/Pay` | `GET` / `POST` | Khởi tạo giao dịch nạp tiền vào ví qua cổng MoMo (ký HMAC-SHA256, redirect tới `payUrl`) | Đăng nhập (Mọi vai trò) |
| `/payment/momo/Upgrade` | `GET` / `POST` | Khởi tạo giao dịch mua gói nâng cấp (`Vip`/`SVip`/`Premium`) qua MoMo hoặc số dư ví | Đăng nhập (Mọi vai trò) |
| `/payment/momo/SavePay` | `POST` | **Webhook IPN** nhận kết quả thanh toán từ máy chủ MoMo để cộng tiền ví / kích hoạt gói nâng cấp | Public (MoMo Server) |

### 5.8. Quản trị Hệ thống (`Area Admin`)

| Endpoint | Method | Chức năng xử lý | Quyền hạn (Auth/Role) |
| :--- | :---: | :--- | :--- |
| `/admin/user/List` & `/admin/user/getList` | `GET` | Giao diện & API dữ liệu danh sách người dùng toàn hệ thống (tìm kiếm, sắp xếp, phân trang, xuất file) | Admin |
| `/admin/user/LockUser` | `POST` | Khóa hoặc mở khóa tài khoản người dùng (`NguoiDung.Trang_Thai`) | Admin |
| `/admin/user/Approve` & `/admin/user/getApprove` | `GET` | Giao diện & API danh sách yêu cầu nâng cấp lên Giáo viên (`PheDuyet`) | Admin |
| `/admin/user/setApprove` | `POST` | Phê duyệt (nâng `Ma_Loai` lên Giáo viên) hoặc từ chối yêu cầu nâng cấp kèm ghi chú lý do | Admin |
| `/admin/user/GiveMoney` & `/admin/user/getGiveMoney` | `GET` | Giao diện & API danh sách yêu cầu rút tiền đang chờ xử lý (`YeuCauThanhToan`) | Admin |
| `/admin/user/setGiveMoney` | `POST` | Xác nhận đã chuyển khoản hoặc từ chối yêu cầu (tự động **hoàn tiền về `ViNguoiDung`** + ghi giao dịch + gửi thông báo) | Admin |
| `/admin/room/List` & `/admin/room/getList` | `GET` | Giao diện & API danh sách toàn bộ lớp học trên hệ thống | Admin |
| `/admin/room/LockRoom` | `POST` | Khóa hoặc mở khóa hoạt động của một lớp học (`LopHoc.Trang_Thai`) | Admin |
| `/admin/room/Report` & `/admin/room/getReport` | `GET` | Giao diện & API danh sách báo cáo vi phạm từ người dùng (`BaoCao`) | Admin |
| `/admin/room/sendNoti` | `POST` | Gửi thông báo trực tiếp từ Admin tới người dùng liên quan | Admin |
| `/admin/room/removeReport` | `POST` | Xóa báo cáo vi phạm sau khi đã xử lý xong | Admin |

---

## 6. Quy tắc Nghiệp vụ, Ánh xạ Giao diện Prototype & Lưu ý Kỹ thuật

### 6.1. Các Quy tắc Nghiệp vụ Quan trọng khi Lập trình
1. **Chia sẻ doanh thu lớp học (90/10):** Khi học viên gọi `/courses/room/setJoinRoom` vào lớp có `Gia_Tien > 0`, kiểm tra `ViNguoiDung.So_Du >= Gia_Tien` → Trừ `100% Gia_Tien` ở ví học viên (ghi `LichSuGiaoDich` chi ra) → Cộng `90% Gia_Tien` vào ví của Giáo viên chủ lớp (ghi `LichSuGiaoDich` thu vào).
2. **Cơ chế tạm giữ & hoàn tiền khi rút tiền:** Khi Giáo viên gửi `/user/vi/ycRutTien`, phải **trừ ngay số tiền rút khỏi `ViNguoiDung.So_Du`** để tránh rút trùng vượt số dư. Nếu Admin từ chối tại `/admin/user/setGiveMoney`, hệ thống **cộng hoàn lại đúng số tiền đó vào `ViNguoiDung.So_Du`**, ghi nhận một dòng `LichSuGiaoDich` ("Hoàn tiền do yêu cầu lúc ... bị từ chối") và đẩy `ThongBao` cho người dùng.
3. **Các gói nâng cấp tài khoản (`GoiNangCap`):**
   - `Vip` (*Gói thân thiết*): `10.000 VNĐ` / hiệu lực `1 tháng` — Khung avatar Vip, biểu tượng cảm xúc đặc biệt, giới hạn upload `50MB`, hỗ trợ 24/7.
   - `SVip` (*Gói tin cậy*): `30.000 VNĐ` / hiệu lực `6 tháng` — Khung avatar SVip và các đặc quyền mở rộng.
   - `Premium` (*Gói tri kỷ*): `50.000 VNĐ` / hiệu lực `1 năm` — Toàn bộ đặc quyền cao nhất, khung Pre, giới hạn upload `100MB`.
4. **Sự kiện quà tặng thành viên mới:** Hỗ trợ sự kiện nhận thưởng ngẫu nhiên `100.000 VNĐ – 200.000 VNĐ` vào ví khi thành viên mới kích hoạt lần đầu (ghi nhận `LichSuGiaoDich` với ghi chú *"Nhận tiền từ quà tặng."*).
5. **Kiểm soát quyền truy cập nội dung lớp học & phòng thi:**
   - Nếu người dùng chưa ghi danh trong `HocSinhThuocLop` (và không phải chủ lớp / Admin), màn hình lớp học chỉ hiển thị thông báo *"Bạn phải là thành viên mới xem được nội dung của lớp !"* kèm nút **Tham gia lớp** và danh sách khóa học gợi ý.
   - Nếu `LopHoc.Trang_Thai` bị khóa/ngừng hoạt động, hiển thị cảnh báo và vô hiệu hóa biểu mẫu đăng bài mới.
   - Khi bắt đầu thi (`/courses/exam/setWorkExam`), bắt buộc kiểm tra đủ 4 điều kiện: (1) Đang trong khoảng `[Ngay_Mo, Ngay_Dong]`, (2) Đúng `Mat_Khau` nếu phòng có đặt mật khẩu, (3) Không tồn tại bản ghi trong `BiCamThi`, (4) Số lượt đã làm trong `ThoiGianLamBai` nhỏ hơn `PhongThi.Luot_Thi`.

### 6.2. Ánh xạ 18 Màn hình Figma Prototype (`docs/prototypes/PROTOTYPE_SPEC.md`)

| # | Tên màn hình (Figma Node) | Controller / Area dự kiến | Thành phần giao diện đặc trưng |
| :-: | :--- | :--- | :--- |
| 1 | **Đăng nhập** (`25:356`) | `AccountController` (`getLogin`) | Intro thống kê số thành viên & lớp mở, Form Email/Pass, Nhớ đăng nhập, nút Google/Facebook |
| 2 | **Đăng ký** (`25:437`) | `AccountController` (`createAccount`) | Form Họ lót, Tên, Email, Mật khẩu, Nhập lại mật khẩu |
| 3 | **Quên pass** (`25:507`) | `AccountController` (`getForgotPassword`) | Form nhập Email nhận link khôi phục mật khẩu |
| 4 | **Trang chủ** (`25:580`) | `DefaultController` (`Index`) | Hero banner, Thống kê (Khóa học, Thành viên, GV, HS), Danh sách chủ đề Tag, Các khóa học phổ biến |
| 5 | **Thông tin** (`25:1133`) | `DefaultController` | Breadcrumbs, Giới thiệu nền tảng, Thống kê & Lý do chọn hệ thống |
| 6 | **Khóa học** (`25:1288`) | `DefaultController` (`courses`) | Ô tìm kiếm tên lớp + tìm kiếm giọng nói, Lưới thẻ khóa học (Ảnh bìa, Tag, GV, Sĩ số, Giá/Miễn phí) |
| 7 | **Sự kiện** (`25:1650`) | `DefaultController` | Thẻ sự kiện "Quà tặng chào mừng thành viên mới (100k–200k VNĐ)" & Khám phá khóa học |
| 8 | **Liên hệ** (`25:1743`) | `DefaultController` | Thông tin liên hệ (Ninh Kiều, Cần Thơ) & Biểu mẫu gửi phản hồi |
| 9 | **Trang quản lý (admin)** (`25:1853`) | `Area Admin / UserController` (`List`) | Sidebar Admin (*QL người dùng, QL lớp học, Phê duyệt GV, Phản hồi - Báo cáo, Chuyển tiền ND*), DataTable có tìm kiếm, phân trang, ẩn/hiện cột, xuất file |
| 10 | **Trang quản trị (Trung tâm cá nhân)** (`25:2297`) | `Area User / ManageController` (`Index`) | Header hồ sơ, Số dư ví, Nút nạp tiền/nâng cấp, Biểu đồ đường ECharts thu/chi, DataTable lịch sử giao dịch |
| 11 | **Nâng cấp tài khoản** (`25:2577`) | `AccountController` (`Upgrade`) | 3 Pricing Cards (`Vip` 10k/1T, `SVip` 30k/6T, `Premium` 50k/1N) kèm nút Mua Ngay |
| 12 | **Thông tin cá nhân** (`25:2776`) | `ProfileController` (`info/{id}`) | Ảnh bìa + Avatar, Sidebar thao tác nhanh, Chi tiết UID/Bí danh/Giới tính/Tuổi/Ngày gia nhập/Mô tả, Thống kê Yêu thích & Ghé thăm |
| 13 | **Chỉnh sửa thông tin** (`25:2959`) | `ProfileController` (`setUpdate`) | Form cập nhật Họ lót, Tên*, Ngày sinh*, Giới tính*, SĐT*, Bí danh, Mô tả |
| 14 | **Thông báo** (`25:3125`) | `Area User / NotificationController` (`Detail`) | Danh sách thông báo cá nhân kèm icon phân loại, thời gian tương đối ("5 ngày trước") và liên kết nhanh |
| 15 | **Danh sách lớp học (Classroom)** (`25:3294`) | `Area Courses / RoomController` | Tìm kiếm lớp, nút Thêm lớp học, khu vực "Lớp của bạn" (GV), "Lớp bạn đã tham gia" (HS) có Load More, Sidebar thống kê & bài đăng gần đây |
| 16 | **Khóa học chưa tham gia** (`25:3694`) | `Area Courses / RoomController` (`detail`) | Banner khóa học, thông báo chặn nội dung khi chưa là thành viên, nút Tham gia lớp, Carousel gợi ý "Dành cho bạn" |
| 17 | **Khóa học đã tham gia** (`25:3901`) | `Area Courses / RoomController` (`detail`) | Bảng tin 3 cột: Trái (Bài ghim "Quan trọng", Liên kết), Giữa (Khung đăng bài + đính kèm file, Feed bài viết), Phải (Thành viên, Báo cáo vi phạm, Đánh giá lớp, Chia sẻ lớp) |
| 18 | **Đổi thông tin lớp học (GV)** (`25:4229`) | `Area Courses / RoomController` (`editRoom`) | Form cập nhật Ảnh bìa lớp, Tên lớp, Bí danh (`xxx-xxx-xxx`), Giá tiền, Mô tả, chọn nhiều Thẻ (`Tag` chips); Sidebar phải cho GV (*Đổi thông tin lớp, Quản lý bài thi, Thống kê, Chia sẻ lớp*) |

### 6.3. Lưu ý Đối chiếu Tài liệu & Định hướng Mở rộng
- **Thống nhất phiên bản Framework:** Mọi mã nguồn viết mới tuân thủ **ASP.NET Core 9 MVC** và **EF Core 9** (bỏ qua ghi chú nháp "ASP.NET Core 6" trong kế hoạch tuần 3–4 của bản Proposal ban đầu).
- **Thống nhất tính năng Đánh giá lớp học:** Hệ thống **có triển khai** chức năng chấm sao và nhận xét lớp học (`DanhGiaLop` + `/courses/room/Rating`), ưu tiên theo thiết kế ERD, đặc tả Use Case `UC11`, đặc tả API và giao diện Prototype.
- **Bảo mật & Kiến trúc khi phát triển tiếp:**
  - Một số endpoint nhạy cảm hiện mới ẩn nút trên giao diện theo vai trò (như `setGhim`, `createExam`, `setBanned`, `ycRutTien`) — khi code hoặc refactor Controller cần **kiểm tra chặt chẽ quyền sở hữu lớp (`LopHoc.Ma_ND == currentUserId`) và vai trò ngay tại phía Server**.
  - Nếu tái cấu trúc hoặc nâng cấp bảo mật (khi được yêu cầu): có thể tách thêm lớp Service/Repository qua Dependency Injection, xác thực `id_token`/`access_token` Google trực tiếp ở phía Server, và nâng cấp hàm băm mật khẩu từ `MD5` lên `BCrypt`/`PBKDF2` mà vẫn tương thích cấu trúc bảng `NguoiDung`.
