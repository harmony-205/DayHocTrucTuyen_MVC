# Bộ Kiểm Thử API bằng Postman — Dạy Học Trực Tuyến

Thư mục này chứa bộ Collection và Environment chuẩn Postman v2.1.0 kèm Test Scripts (`pm.test`) kiểm tra:
- Mã trạng thái HTTP (`200`, `302`, `400`, `401`, `403`, `404`)
- Cấu trúc JSON Schema trả về
- Thời gian phản hồi dưới `500ms`
- Tự động lấy `__RequestVerificationToken` và giữ phiên Cookie Authentication cho luồng RBAC (Admin được phép `200` vs Học sinh bị chặn `403`).

## Cách sử dụng
1. Chạy ứng dụng local:
   ```powershell
   dotnet run --project DayHocTrucTuyen
   ```
2. Mở Postman → **Import** cả 2 tệp:
   - `DayHocTrucTuyen.postman_collection.json`
   - `DayHocTrucTuyen.postman_environment.json`
3. Chọn Environment **DayHocTrucTuyen - Local** (cập nhật `baseUrl` nếu chạy cổng khác `https://localhost:7150`).
4. Trong **Settings → General**, tắt tạm **SSL certificate verification** khi chạy chứng chỉ HTTPS tự ký ở local.
5. Nhấn **Run collection** (Collection Runner) để chạy tuần tự cả 6 thư mục kiểm thử hoặc chạy qua Newman CLI:
   ```powershell
   newman run docs/postman/DayHocTrucTuyen.postman_collection.json -e docs/postman/DayHocTrucTuyen.postman_environment.json --insecure
   ```
