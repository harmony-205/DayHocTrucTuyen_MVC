# TESTING.md — Quy chuẩn Kiểm thử Tự động & Kiểm thử API

> Tài liệu này đóng vai trò **Bộ quy tắc kiểm thử chuẩn (Testing Rulebook)** của dự án `DayHocTrucTuyen_MVC` — tương đương vai trò của [CLAUDE.md](CLAUDE.md) về mặt kiểm thử. Được biên soạn bám sát 2 tài liệu hướng dẫn chuẩn:
> - `docs/guides/huong_dan_unit_test.pdf` (xUnit, AAA, F.I.R.S.T, Moq, Code Coverage)
> - `docs/guides/huong_dan_kiem_thu_api.pdf` (Postman, Swagger, `WebApplicationFactory`, RBAC API Testing, k6)
>
> Danh sách chi tiết các ca kiểm thử ánh xạ theo 6 luồng nghiệp vụ xem tại [docs/TEST_CASES.md](docs/TEST_CASES.md).

---

## 1. Kim tự tháp Kiểm thử (Testing Pyramid) trong Dự án

Hệ thống tổ chức kiểm thử theo **3 tầng chuẩn**, đảm bảo số lượng **Unit Test lớn nhất** (nhanh, cô lập, chi phí thấp), kế đến là **Integration / API Test** (kiểm chứng pipeline HTTP & phân quyền thực tế), và cuối cùng là **Manual / Smoke / E2E Test**:

```text
                /\
               /E2E\          ← Ít nhất: Smoke test giao diện trình duyệt / Postman Runner
              /------\
             /  API / \       ← Vừa phải: DayHocTrucTuyen.IntegrationTests (54 tests)
            / Integr.  \        + Postman Collection v2.1.0 (docs/postman/) + Swagger UI
           /------------\
          /  Unit Test   \    ← Nhiều nhất: DayHocTrucTuyen.Tests (165 tests)
         /----------------\     xUnit + Moq 4.20.72 + EF Core InMemory (chạy < 5 giây)
```

| Tầng kiểm thử | Dự án / Công cụ | Phạm vi kiểm chứng | Số lượng hiện tại |
| :--- | :--- | :--- | :---: |
| **1. Unit Test (Cô lập)** | `DayHocTrucTuyen.Tests` (`xUnit` + `Moq 4.20.72`) | Domain Entities, `PermissionHandler`, `CourseService`, `ExamService`, `ExamController` (mock 100%), logic Controller nghiệp vụ với InMemory DB | **165 tests** |
| **2. Integration / API Test** | `DayHocTrucTuyen.IntegrationTests` (`WebApplicationFactory<Program>`) | Toàn bộ HTTP pipeline: Middleware, Routing, Cookie Auth, CSRF AntiForgery, Model Binding, JSON Schema, MoMo IPN, Ma trận RBAC `200`/`302`/`400`/`401`/`403`/`404` | **54 tests** |
| **3. API Manual / Runner** | `docs/postman/` (Postman Collection + Newman CLI) & `/swagger` | Kiểm thử lặp lại theo 6 thư mục nghiệp vụ, xác minh status code, JSON schema và thời gian phản hồi `< 500ms` | **Collection v2.1.0** |
| **4. Performance / Load *(mở rộng)*** | `k6` (JavaScript) | Đo chịu tải đồng thời (VUs), độ trễ `p95`/`p99` trên các endpoint đọc nhiều (`/default/courses`, `/health`) | Tham chiếu mục 6.4 |

---

## 2. Nguyên tắc F.I.R.S.T, Mẫu AAA & Quy tắc Đặt tên Test

### 2.1. Nguyên tắc F.I.R.S.T (Bắt buộc cho mọi Unit Test)
- **F — Fast (Nhanh):** Mỗi Unit Test chạy trong vài mili-giây; toàn bộ 165 Unit Tests chạy xong trong ~4 giây. Không gọi SQL Server thật, không gọi mạng thật (Google/MoMo/SMTP), không `Thread.Sleep`.
- **I — Independent (Độc lập):** Không chia sẻ trạng thái tĩnh (`static`) hoặc cùng một tên In-Memory Database giữa các test; mỗi test khởi tạo `Guid.NewGuid()` riêng cho DbContext và `new Mock<T>()` riêng trong bước **Arrange**.
- **R — Repeatable (Lặp lại được):** Chạy 100 lần trên Windows Local hay Ubuntu CI (GitHub Actions) đều ra cùng một kết quả. Thời gian hệ thống được tiêm qua `IDateTimeProvider` để loại bỏ hoàn toàn *flaky test*.
- **S — Self-validating (Tự xác nhận):** Trả về `Pass` / `Fail` rõ ràng bằng `Assert.*` và `Mock.Verify(...)`, không cần đọc log thủ công.
- **T — Timely (Đúng lúc):** Viết test song song với mã nghiệp vụ hoặc ngay trước khi mở Pull Request vào `main`.

### 2.2. Cấu trúc chuẩn AAA (Arrange – Act – Assert)
Mọi phương thức kiểm thử **bắt buộc** phân tách rõ 3 khối bằng comment `// Arrange`, `// Act`, `// Assert`:

```csharp
[Fact]
public async Task CreateExam_GiaoVienKhongPhaiChuLop_TraVe403ForbidVaKhongGoiCreateExamAsync()
{
    // Arrange — Khởi tạo Mock, dữ liệu lớp học & ngữ cảnh người dùng
    var mockExam = new Mock<IExamService>();
    var mockCourse = new Mock<ICourseService>();
    var mockClock = new Mock<IDateTimeProvider>();
    var lop = BuildCourse(maLop: "L000003", ownerId: "U000006");

    mockCourse.Setup(c => c.FindCourseAsync("L000003", false, It.IsAny<CancellationToken>()))
              .ReturnsAsync(lop);
    mockCourse.Setup(c => c.CanManageCourse(lop, "U000002")).Returns(false);

    var controller = CreateController(mockExam, mockCourse, mockClock, maNd: "U000002");

    // Act — Thực thi đúng 1 hành vi cần kiểm thử
    var result = await controller.CreateExam(input);

    // Assert — Khẳng định kết quả trả về & xác minh không có tác dụng phụ
    Assert.IsType<ForbidResult>(result);
    mockExam.Verify(
        e => e.CreateExamAsync(It.IsAny<LopHoc>(), It.IsAny<string>(), It.IsAny<CreateExamInputVM>(), It.IsAny<CancellationToken>()),
        Times.Never);
}
```

### 2.3. Quy tắc đặt tên Test
Áp dụng nhất quán mẫu 3 phần:

```text
TenPhuongThuc_DieuKienDauVao_KetQuaMongDoi
```

- **Tốt:**
  - `XepLoaiDiem_DiemNgoaiKhoang0Den10_NemNgoaiLeArgumentOutOfRange`
  - `SavePay_ChuKySai_TuChoi400VaKhongCongTien`
  - `ViewExam_HocVienCoTinhXemDiemHocVienKhac_TraVe403ForbidVaKhongTruyVanDapAn`
- **Không chấp nhận:** `Test1`, `TestExam`, `CheckLogin`, `MethodTest`.

---

## 3. Chuẩn xUnit (`[Fact]`, `[Theory]`) & Bộ `Assert`

### 3.1. Khi nào dùng `[Fact]` vs `[Theory]`
| Thuộc tính | Khi nào sử dụng | Ví dụ trong dự án |
| :--- | :--- | :--- |
| **`[Fact]`** | Kiểm thử 1 kịch bản cụ thể không cần tham số hóa (thường dùng cho luồng điều phối, ngoại lệ đặc thù, Verify tương tác Mock). | `WorkExam_LuotThiDaHetGioTheoClockGiaLap_ChotLuotThiDungMotLanVaRedirectSangViewExam` |
| **`[Theory]` + `[InlineData]`** | Kiểm thử cùng 1 logic với nhiều bộ dữ liệu (phân vùng tương đương, giá trị biên, ma trận RBAC nhiều endpoint/vai trò). | `XepLoaiDiem_DiemHopLeTaiCacMocBien_TraVeXepLoaiDung`, `AdminRbacPolicies_HocSinhKhongCoQuyen_BiTuChoi403Forbidden` |

### 3.2. Các phương thức `Assert` chuẩn ưu tiên
- `Assert.Equal(expected, actual)` / `Assert.NotEqual(...)` — So sánh giá trị cụ thể.
- `Assert.True(cond)` / `Assert.False(cond)` — Kiểm tra điều kiện logic (tuyệt đối không viết `Assert.True(true)`).
- `Assert.Null(obj)` / `Assert.NotNull(obj)` — Xác minh có/không tồn tại dữ liệu.
- `Assert.IsType<T>(result)` — Xác minh chính xác loại `IActionResult` (`ViewResult`, `JsonResult`, `RedirectResult`, `ForbidResult`, `NotFoundResult`, `BadRequestObjectResult`, `ChallengeResult`).
- `Assert.Throws<TException>(() => ...)` — Xác minh ném đúng ngoại lệ khi dữ liệu ngoài miền (VD: `ArgumentOutOfRangeException`).
- `Assert.Contains(item, collection)` / `Assert.Single(...)` / `Assert.Empty(...)` — Kiểm tra tập hợp & thông điệp lỗi.

---

## 4. Nguyên tắc Test Double & Mocking với Moq (`Moq 4.20.72`)

### 4.1. Phân biệt Stub, Mock và Fake trong dự án
- **Stub:** Giả lập giá trị trả về cố định bằng `mock.Setup(...).Returns(...)` hoặc `.ReturnsAsync(...)`.
- **Mock:** Ngoài `Setup`, dùng `mock.Verify(..., Times.Once)` hoặc `Times.Never` để xác nhận phương thức phụ thuộc **có được gọi đúng số lần với đúng tham số hay không**.
- **Fake:** Cài đặt nhẹ hoạt động thật trong bộ nhớ, chỉ dùng cho test (VD: EF Core `UseInMemoryDatabase`, `FakeDevEmailService`, `FakeAuthService`).

### 4.2. Các Interface bắt buộc tách để Mock (Dependency Injection)
Mọi phụ thuộc bên ngoài hoặc nghiệp vụ phức tạp phải đi qua Interface để cô lập đối tượng đang kiểm thử (SUT):
- `IPermissionService` — Mock trong `PermissionHandlerMoqTests` (cô lập hoàn toàn khỏi CSDL và `IMemoryCache`).
- `ICourseService` & `IExamService` — Mock trong `ExamControllerMoqTests` (cô lập 100% `ExamController` khỏi EF Core).
- `IDateTimeProvider` — Mock trong `ExamAndCourseBusinessLogicTests`, `ExamControllerMoqTests`, `BusinessFlowsGapTests` (kiểm soát chính xác thời điểm trước `NgayMo`, sau `NgayDong`, quá hạn `Deadline + 15s`).
- `IGoogleAuthService`, `IEmailService`, `IMomoPaymentService` — Cô lập hoàn toàn khỏi API bên thứ ba (Google, Gmail SMTP, MoMo).

### 4.3. Quy tắc `Setup` vs `Verify` (Bắt buộc)
1. **Kiểm tra Happy Path → `Times.Once`:** Xác nhận khi điều kiện hợp lệ, thao tác ghi/xử lý được gọi đúng 1 lần với đúng tham số (tránh gọi trùng 2 lần gây trừ tiền kép hoặc tạo 2 lượt thi).
2. **Kiểm tra Negative / 403 / Validation Fail → `Times.Never`:** Xác nhận khi bị chặn quyền hoặc sai điều kiện, **KHÔNG có hành động ngoài ý muốn nào xảy ra** (VD: `CreateExamAsync`, `DeleteQuestionAsync`, `SubmitAttemptAsync`, `InvalidateUserCache` không bao giờ bị gọi).
3. **Không Over-mocking:** Chỉ Mock các *phụ thuộc* của SUT — **tuyệt đối không** Mock chính lớp đang cần kiểm thử.
4. **Dùng `It.IsAny<CancellationToken>()`** khi `Setup`/`Verify` các phương thức `async` có tham số `CancellationToken` mặc định để tránh lỗi không khớp tham số.

---

## 5. Quy trình Thiết kế Test Case từ Đặc tả Nghiệp vụ

Khi tiếp nhận bất kỳ tính năng hoặc quy trình nghiệp vụ nào từ [CLAUDE.md](CLAUDE.md), lập trình viên thiết kế ca kiểm thử theo **5 kỹ thuật chuẩn** sau rồi ghi vào [docs/TEST_CASES.md](docs/TEST_CASES.md):

| Bước | Kỹ thuật thiết kế | Mục tiêu áp dụng vào dự án | Ví dụ cụ thể |
| :-: | :--- | :--- | :--- |
| **1** | **Happy Path (Luồng chính)** | Xác minh luồng nghiệp vụ chuẩn đi trọn vẹn từ đầu tới cuối, cập nhật đúng trạng thái DB & thông báo. | Học viên vào thi đạt 4 điều kiện → lưu đáp án → nộp bài → tính đúng điểm 10/10. |
| **2** | **Phân vùng tương đương (Equivalence Partitioning)** | Chia miền đầu vào thành các lớp hợp lệ / không hợp lệ đại diện để dùng `[Theory]` + `[InlineData]`. | 3 vai trò (`01`, `02`, `03`); 3 gói nâng cấp (`VIP`, `SVIP`, `PRE`); 4 mức xếp loại điểm. |
| **3** | **Phân tích giá trị biên (Boundary Value Analysis)** | Kiểm tra sát ranh giới hợp lệ/không hợp lệ (`0`, âm, rỗng, `null`, mốc chuyển bậc, sát giờ mở/đóng). | `XepLoaiDiem`: `-0.01`, `0.0`, `5.49`, `5.5`, `6.99`, `7.0`, `8.49`, `8.5`, `10.0`, `10.01`; `TinhChiaDoanhThu`: `-1`, `0`, `60000`; `StartExam` trước `NgayMo` đúng `1 giây`; `SaveAnswer` quá hạn `Deadline + 20s` (vượt grace `15s`). |
| **4** | **Negative & Security Testing** | Giả lập dữ liệu sai, tấn công giả mạo, gọi trùng (replay/idempotency), trạng thái bị khóa. | Chữ ký MoMo IPN giả (`400`), gọi IPN trùng `orderId` (chỉ cộng tiền 1 lần), giả mạo email Google (`401`), từ chối rút tiền 2 lần (chống hoàn tiền kép), token reset hết hạn. |
| **5** | **Ma trận RBAC & Row-Level Security** | Mỗi quyền RBAC phải có ít nhất 1 ca **ĐƯỢC PHÉP (`200`)** và 1 ca **BỊ TỪ CHỐI (`403`)**; mỗi tài nguyên có chủ sở hữu phải kiểm tra người cùng vai trò nhưng **sai chủ sở hữu (`403`)**. | Admin `200` vs GV/HS `403` trên `/admin/*`; GV lớp khác `403` trên `EditRoom`/`Manage`/`SetGhim`; HV ngoài lớp `403` trên `PreExam`/`WorkExam`; HV A xem điểm HV B → `403`. |

---

## 6. Kiểm thử API & Tích hợp (`WebApplicationFactory`, Swagger, Postman)

### 6.1. Integration Test tự động (`DayHocTrucTuyen.IntegrationTests`)
- Yêu cầu cuối `Program.cs` luôn giữ `public partial class Program { }`.
- `CustomWebApplicationFactory` thay thế SQL Server thật bằng EF Core **In-Memory Database** cô lập theo từng phiên test và tự động seed dữ liệu chuẩn (`EnsureSeededAsync`), đồng thời tắt `AllowAutoRedirect` khi cần khẳng định mã `302 Redirect` sang `/account/getLogin`.
- Mọi Integration Test **phải kiểm chứng đồng thời**:
  1. **Mã trạng thái HTTP chuẩn:** `200 OK`, `302 Found` (chưa đăng nhập trên MVC Cookie), `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.
  2. **Cấu trúc Response (JSON Schema / Content-Type):** Deserialize và Assert từng thuộc tính quan trọng (`total`, `rows`, `status`, `success`, `soDuMoi`...) thay vì chỉ kiểm tra status code.
  3. **Tác dụng phụ trong CSDL:** Kiểm tra bản ghi thực tế sau request (số dư ví, trạng thái `PheDuyet`/`YeuCauThanhToan`, bảng `ThongBao`, `LichSuGiaoDich`).

### 6.2. Kiểm thử API với Swagger UI & Postman / Newman
- **Swagger UI:** Khởi chạy `dotnet run --project DayHocTrucTuyen --launch-profile https` và mở `https://localhost:7062/swagger` để khám phá và thử nhanh từng endpoint.
- **Postman Collection (`docs/postman/`):**
  - Environment chuẩn: `DayHocTrucTuyen.postman_environment.json` với `baseUrl = https://localhost:7062` (khớp `launchSettings.json`).
  - Mỗi request gắn sẵn Test Script (`pm.test`) xác nhận: mã HTTP, cấu trúc JSON trả về, thời gian phản hồi `< 500ms`, tự động trích xuất `__RequestVerificationToken` và giữ phiên Cookie.
  - Chạy tự động bằng dòng lệnh Newman:
    ```powershell
    newman run docs/postman/DayHocTrucTuyen.postman_collection.json -e docs/postman/DayHocTrucTuyen.postman_environment.json --insecure
    ```

### 6.3. Bảng mã trạng thái HTTP chuẩn áp dụng trong dự án

| Mã HTTP | Ý nghĩa trong `DayHocTrucTuyen_MVC` | Ví dụ endpoint |
| :-: | :--- | :--- |
| **`200 OK`** | Xử lý thành công (trả View HTML hoặc JSON dữ liệu) | `/health`, `/default/courses`, `/admin/user/getList` (Admin) |
| **`302 Found`** | Chưa đăng nhập truy cập trang bảo vệ MVC (chuyển tới `/account/getLogin`) hoặc redirect sau POST form hợp lệ | Truy cập `/admin/user/List` khi chưa đăng nhập |
| **`400 Bad Request`** | Sai validate đầu vào, sai chữ ký MoMo IPN, tự khóa chính mình, xử lý lại đơn đã duyệt, hết hạn lưu đáp án | `/payment/momo/SavePay` (sai signature), `/admin/user/LockUser` (tự khóa) |
| **`401 Unauthorized`** | Thiếu hoặc sai token xác thực API (Google token giả/sai `aud`) | `/account/loginWithGoogle` |
| **`403 Forbidden`** | Đã đăng nhập nhưng thiếu mã quyền RBAC hoặc vi phạm Row-Level Security | Học sinh/GV gọi `/admin/*`, GV lớp khác gọi `EditRoom`/`Manage`, HV A xem điểm HV B |
| **`404 Not Found`** | Không tìm thấy tài nguyên (`Ma_ND`, `Ma_Lop`, `Ma_Phong`, câu hỏi) | `/profile/info/U999999`, `/courses/exam/Manage/P999999` |

### 6.4. Kiểm thử hiệu năng cơ bản (`k6` — định hướng mở rộng)
Trước khi triển khai sản phẩm thực tế có lưu lượng cao, khuyến nghị chạy script `k6` (50 VUs trong 30 giây) trên các endpoint công khai đọc nhiều (`/default/courses?offset=0&limit=9`, `/health`) để theo dõi `p95 < 300ms` và tỷ lệ lỗi `0%`.

---

## 7. Chạy Test, Phân tích Output & Đo lường Code Coverage

### 7.1. Các lệnh chuẩn trong dự án
```powershell
# 1. Chạy toàn bộ 219 test (Unit + Integration) kèm chi tiết tên từng test
dotnet test DayHocTrucTuyen.sln --logger "console;verbosity=normal"

# 2. Lọc chạy nhanh theo nhóm/tên test (VD: chỉ chạy bộ Moq hoặc bộ Exam)
dotnet test DayHocTrucTuyen.sln --filter "FullyQualifiedName~Moq"
dotnet test DayHocTrucTuyen.sln --filter "FullyQualifiedName~Exam"

# 3. Chạy test thu thập báo cáo XPlat Code Coverage (Cobertura XML)
dotnet test DayHocTrucTuyen.sln --collect:"XPlat Code Coverage" --results-directory ./TestResults

# 4. Sinh báo cáo HTML trực quan (tùy chọn khi cài reportgenerator)
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./coverage-report"
```

### 7.2. Cách phân tích Output & Đọc đúng chỉ số Code Coverage
1. **Khi test `FAIL`:** Đọc ngay tên test theo chuẩn `TenPhuongThuc_DieuKienDauVao_KetQuaMongDoi` để định vị hành vi lỗi → đối chiếu `Expected` vs `Actual` (hoặc thông báo `MockException` khi `Verify` sai số lần gọi) → kiểm tra stack trace trỏ tới dòng Assert.
2. **Đọc chỉ số Code Coverage một cách thực chất:**
   - **Line Coverage** cho biết tỷ lệ dòng lệnh đã được thực thi; **Branch Coverage** cho biết tỷ lệ nhánh rẽ (`if`/`else`/`switch`/`?:`) đã đi qua.
   - Khi đánh giá độ phủ của dự án ASP.NET Core MVC, **tách riêng** độ phủ mã nguồn nghiệp vụ C# (Services, Controllers, Authorization Handlers, Domain Entities) khỏi mã tự sinh (EF Core `Migrations/` và Razor `.cshtml` biên dịch).
   - **Code Coverage là chỉ số tham khảo để phát hiện vùng code chưa được kiểm thử — KHÔNG phải mục tiêu tuyệt đối:** 100% coverage với các Assert hình thức vẫn vô nghĩa nếu thiếu kiểm thử biên, thiếu kiểm thử ngoại lệ hoặc thiếu kiểm thử phân quyền `403`.
3. **Tích hợp CI/CD bắt buộc:** Workflow `.github/workflows/ci.yml` tự động chạy `dotnet restore` → `dotnet build -c Release` → `dotnet test --collect:"XPlat Code Coverage"` trên mọi `push` và `pull_request` vào `main`. Kết hợp **Branch Protection**, Pull Request chỉ được merge khi **100% bài test PASS**.

---

## 8. Các Lỗi Thường Gặp Cần Tránh

| Lỗi thường gặp | Hậu quả | Cách phòng tránh bắt buộc trong dự án |
| :--- | :--- | :--- |
| **Chỉ kiểm thử Happy Path** | Bỏ sót lỗi validate, lỗ hổng phân quyền, hoàn tiền 2 lần, quá hạn thi. | Mọi nghiệp vụ trong `docs/TEST_CASES.md` phải có cặp ca thành công + ca lỗi/ngoại lệ/403. |
| **Phụ thuộc thứ tự chạy / chia sẻ DB chung** | Test chạy lẻ pass nhưng chạy cả bộ fail ngẫu nhiên. | Mỗi Unit Test tạo InMemory DB tên `Guid.NewGuid()` riêng; Integration Test tự khởi tạo dữ liệu sạch hoặc không làm hỏng bản ghi test khác. |
| **Flaky Test do `DateTime.Now` hoặc `Thread.Sleep`** | Test lúc pass lúc fail theo giờ máy chủ CI. | Tiêm `IDateTimeProvider` và mock thời gian cố định trong test thi cử/hết hạn. |
| **Mock quá nhiều (Over-mocking)** | Test chỉ xác nhận lại chính câu lệnh `Setup`, không bắt được lỗi thật. | Chỉ Mock phụ thuộc ngoài (`IPermissionService`, `ICourseService`, `IExamService`, `IDateTimeProvider`), không Mock SUT. |
| **`NullReferenceException` hoặc `Verify` fail sai tham số** | Quên `Setup` phương thức phụ thuộc hoặc truyền sai `CancellationToken`. | `Setup` đầy đủ hành vi cần gọi và dùng `It.IsAny<CancellationToken>()` cho hàm `async`. |
| **Chỉ kiểm tra HTTP 200 mà quên kiểm tra Schema & DB** | API trả `200` nhưng thiếu trường JSON hoặc không thực sự lưu CSDL. | Luôn Assert cả status code, cấu trúc JSON và trạng thái dữ liệu sau khi gọi API. |
| **Kiểm thử trên CSDL Production/Local thật** | Xóa hoặc làm bẩn dữ liệu người dùng thật. | Tự động hóa test luôn chạy trên EF Core In-Memory Database; Postman local dùng tài khoản mẫu seed riêng. |
