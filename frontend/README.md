# LearnLedger

Giao diện React dùng API giả lập MSW. Chỉ dùng dữ liệu giả. Không nhập mật khẩu thật.

## Chạy thử

Dùng Node.js 22.15.1 hoặc bản tương thích với Vite 8. Trong thư mục frontend chạy `npm ci`, sau đó `npm run dev`. Mở http://localhost:5173/ và chọn **Đăng nhập bằng tài khoản mẫu**. Nếu muốn gõ thủ công, tên mẫu là `mau`, mật khẩu mẫu là `MatKhauGia123`.

- `npm run build` kiểm tra TypeScript strict và tạo bản tĩnh trong dist.
- `npm test` chạy Playwright với Chrome đã cài và máy chủ phát triển đang chạy ở cổng 5173. Kiểm tra giao diện, thao tác và ghi ảnh sáng và tối vào thư mục screenshots ở gốc dự án. Bài thử sao chép dùng bộ nhớ tạm của trình duyệt.

## Giao diện

Lần đầu mở web dùng chế độ tối. Nút mặt trời hoặc mặt trăng trên màn đăng nhập và thanh điều hướng chuyển chế độ. Trình duyệt lưu lựa chọn trong localStorage với khoá learnledger.theme. Nếu trình duyệt chặn lưu trữ, lựa chọn chỉ có hiệu lực trong trang đang mở.

## Dữ liệu và cách tính

MSW giữ 8 khách, 10 tài khoản, 14 đơn trong bộ nhớ. Tải lại trang sẽ khôi phục dữ liệu mẫu. Trạng thái đăng nhập mẫu lưu theo phiên của thẻ trình duyệt. Xoá khách sẽ xoá cả tài khoản và đơn liên quan sau khi xác nhận.

- Lãi bằng giá trừ chi phí tool và chi phí khác. Tiền chưa thu bằng giá trừ số đã thu. Trạng thái thanh toán tự suy ra từ số đã thu.
- Tháng tính theo ngày nhận đơn. Đơn huỷ không tính vào báo cáo. Số đơn xong là số đơn của tháng nhận hiện đã hoàn thành.
- Thẻ tiền chưa thu tính toàn bộ thời gian. Hạn chót gồm đơn chưa xong đã quá hạn và đơn đến hạn trong 7 ngày tới.

## Giai đoạn 2

Các lời gọi trong src/api dùng tiền tố /api. Đặt VITE_API_URL thành URL gốc API gồm cả /api để bỏ qua MSW khi có máy chủ cùng hợp đồng. Máy chủ phải kiểm tra phiên và quyền truy cập.

Bản mẫu trả mật khẩu giả cho giao diện và chỉ che khi hiển thị. Giai đoạn 2, BE C# sẽ mã hoá mật khẩu khách khi lưu bằng AES-256-GCM, khoá ở biến môi trường máy chủ. Danh sách không trả mật khẩu. FE chỉ nhận mật khẩu khi bấm hiện. Khi triển khai cần bổ sung luồng lấy bí mật theo yêu cầu và điều chỉnh thao tác sao chép tương ứng. Không ghi mật khẩu vào nhật ký hoặc URL.
