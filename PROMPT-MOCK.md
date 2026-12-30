# PROMPT CHO CODEX — LearnLedger, giai đoạn 1: FE React + Mock API

Act as a senior React frontend developer kiêm product designer. Làm đúng từng mục dưới đây, tự chạy tới khi xong, đừng dừng giữa chừng để hỏi những thứ đã ghi rõ trong file này.

## 1. Mục tiêu (một việc duy nhất)

Dựng bản FE hoàn chỉnh chạy được của web **LearnLedger** (tên chính thức, anh Tùng đã chốt ngày 30/12/2026) tại `D:\LearnLedger\frontend`, dùng **Mock API** (MSW) thay cho backend thật. Xong giai đoạn này anh Tùng mở web lên dùng thử được mọi màn, mọi nút bấm được, dữ liệu giả nhưng tính tiền đúng thật. Backend C# và Supabase là giai đoạn 2, KHÔNG làm trong prompt này.

LearnLedger là web nội bộ một người dùng (chỉ anh Tùng) để quản lý dịch vụ làm môn Coursera cho khách:
- Lưu thông tin khách hàng, tài khoản + mật khẩu khách gửi, ghi chú.
- Lưu từng đơn/môn: khách nào, môn gì, giá khách trả, tiền tool, lãi còn lại, trạng thái, hạn chót.
- Tính tiền: lãi một môn = giá khách trả − tiền tool − chi phí khác. Tổng doanh thu, tổng chi tool, tổng lãi, tiền đã thu / chưa thu, theo tháng.

## 2. Nơi làm việc và phạm vi file

- Tạo thư mục `D:\LearnLedger` nếu chưa có. Toàn bộ code FE nằm trong `D:\LearnLedger\frontend`.
- File prompt này nằm ở `D:\LearnLedger\PROMPT-MOCK.md`, giữ nguyên, không sửa.
- Nếu `D:\LearnLedger` chưa có git thì `git init` ở đó, nhánh `main`.
- Chỉ được tạo/sửa file bên trong `D:\LearnLedger`. Không đụng thư mục dự án khác trên máy.

## 3. Stack (bắt buộc)

- React 19 + TypeScript strict + Vite (bản stable mới nhất lúc scaffold; ghi version thật vào báo cáo cuối).
- Tailwind CSS v4 (CSS-first, `@theme`, semantic token).
- React Router cho điều hướng, TanStack Query cho dữ liệu từ API, React Hook Form + Zod cho form, MSW cho Mock API, lucide-react cho icon (một bộ icon duy nhất).
- Font: Be Vietnam Pro (hỗ trợ tiếng Việt đầy đủ), số tiền dùng `font-variant-numeric: tabular-nums`.
- Không thêm thư viện UI kit nặng (không MUI/AntD). Tự dựng component theo token ở mục 6.
- File nào cũng giữ gọn, một component một file, named export, không file nghìn dòng.

## 4. Dữ liệu và Mock API (hợp đồng cho BE C# sau này)

Định nghĩa type rõ ràng, đặt ở `src/types.ts` (hoặc tách theo feature nếu gọn hơn):

- `Customer`: id, name, contact (Zalo/Facebook/số điện thoại, một ô chữ tự do), note, createdAt.
- `Credential` (tài khoản khách gửi): id, customerId, platform (mặc định "Coursera"), username, password, note, updatedAt.
- `Order` (đơn/môn): id, customerId, credentialId (có thể trống), courseName, price (giá khách trả, VNĐ, số nguyên), toolCost (tiền tool), otherCost (chi phí khác, mặc định 0), status, paymentStatus, receivedDate, deadline, completedDate (có thể trống), note.
  - status: `chua-lam` | `dang-lam` | `xong` | `huy`
  - paymentStatus: `chua-thu` | `da-coc` | `da-thu-du`, kèm `paidAmount` (số đã thu).
  - Lãi một đơn tính ở tầng hiển thị/service: `profit = price - toolCost - otherCost`. Không lưu profit cứng vào dữ liệu.
- `DashboardSummary`: doanh thu tháng, chi tool tháng, lãi tháng, tổng lãi toàn thời gian, tiền chưa thu, số đơn đang làm, danh sách đơn sắp tới hạn (7 ngày), doanh thu + lãi 6 tháng gần nhất.

Mock API bằng MSW, đúng các endpoint này (BE C# giai đoạn 2 sẽ làm y hệt):
- `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`
- `GET/POST /api/customers`, `GET/PUT/DELETE /api/customers/:id`
- `GET/POST /api/credentials`, `PUT/DELETE /api/credentials/:id`
- `GET/POST /api/orders`, `PUT/DELETE /api/orders/:id`
- `GET /api/dashboard/summary`

Quy tắc mock:
- Dữ liệu mẫu là dữ liệu GIẢ hoàn toàn (tên khách giả, mật khẩu giả kiểu `MatKhauGia123`), khoảng 8 khách, 10 tài khoản, 14 đơn trải 6 tháng, có đơn sắp tới hạn và đơn chưa thu tiền để dashboard có số thật mà xem. TUYỆT ĐỐI không bịa dữ liệu trông như thật của người thật.
- CRUD phải chạy thật trên dữ liệu mock trong bộ nhớ (thêm/sửa/xoá thấy ngay, tải lại trang thì về dữ liệu mẫu, chấp nhận được ở giai đoạn mock, ghi rõ trong báo cáo).
- Tầng gọi API tách riêng ở `src/api/` (client + từng service), component không gọi fetch trực tiếp. Sau này đổi sang BE thật chỉ sửa base URL.
- Đăng nhập mock: một tài khoản mẫu, hiện sẵn nút "Đăng nhập bằng tài khoản mẫu" bấm một phát vào luôn. Sai mật khẩu thì báo lỗi rõ ràng. Chưa đăng nhập mà vào trang trong thì tự chuyển về màn đăng nhập.

## 5. Các màn hình (đủ, không thừa)

Điều hướng: máy tính dùng thanh bên trái, điện thoại dùng thanh dưới cùng. 5 mục: **Tổng quan, Đơn hàng, Khách hàng, Tài khoản, Thống kê**. Thêm nút đăng xuất.

1. **Đăng nhập**: logo + tên LearnLedger, ô tên đăng nhập, ô mật khẩu (có nút hiện/ẩn), nút đăng nhập, nút tài khoản mẫu. Nền có điểm nhấn thị giác nhẹ (không gradient tím-hồng).
2. **Tổng quan**: thẻ số liệu (lãi tháng này, doanh thu tháng, chi tool tháng, tiền chưa thu), đơn đang làm, đơn sắp tới hạn kèm số ngày còn lại (quá hạn tô đỏ), biểu đồ cột doanh thu/lãi 6 tháng (tự vẽ bằng SVG/CSS, không thêm thư viện biểu đồ nặng nếu không cần). Bấm vào đơn là mở chi tiết/sửa đơn đó.
3. **Đơn hàng**: danh sách đơn, lọc theo trạng thái + trạng thái thu tiền, tìm kiếm theo tên khách/môn, sắp xếp theo hạn chót. Mỗi đơn hiện: khách, môn, giá, tiền tool, lãi (nổi bật), trạng thái, hạn chót. Thêm/sửa đơn bằng form (hộp thoại trên máy tính, trượt từ dưới lên trên điện thoại): chọn khách (hoặc tạo nhanh khách mới ngay trong form), tên môn, giá, tiền tool, chi phí khác, đã thu, trạng thái, ngày nhận, hạn chót, ghi chú. Khi gõ tiền, hiện ngay dòng tính trực tiếp: "Giá 500.000 − Tool 120.000 − Khác 0 = Lãi 380.000". Xoá đơn phải hỏi xác nhận.
4. **Khách hàng**: danh sách + tìm kiếm, thêm/sửa/xoá khách, bấm vào khách xem chi tiết: thông tin liên hệ, ghi chú, các tài khoản của khách, các đơn của khách, tổng tiền khách đã trả, tổng lãi từ khách đó.
5. **Tài khoản**: danh sách tài khoản khách gửi, nhóm theo khách, tìm kiếm. Mật khẩu mặc định che `••••••••`, có nút hiện (tự che lại sau 15 giây), nút sao chép tên đăng nhập và mật khẩu (sao chép xong báo nhỏ "Đã sao chép"). Thêm/sửa/xoá tài khoản.
6. **Thống kê**: bảng theo tháng (doanh thu, chi tool, lãi, số đơn xong), tổng toàn thời gian, môn làm nhiều nhất, khách mang lại lãi nhiều nhất. Chọn khoảng tháng để xem.

Mọi màn có đủ trạng thái: đang tải (khung xương đúng bố cục), trống (giải thích + nút hành động), lỗi (thông báo + nút thử lại). Tiền hiển thị dạng `1.250.000đ`, nhập tiền tự định dạng dấu chấm ngăn nghìn khi gõ.

## 6. Thiết kế (áp đúng, đây là phần anh Tùng chấm kỹ)

Hướng thiết kế một lane duy nhất: **tối, chính xác, kiểu sổ cái fintech** — nền gần đen có sắc, một màu nhấn duy nhất, số tiền là nhân vật chính.

- Logo LearnLedger (anh Tùng đã chốt mẫu, dựng đúng bằng SVG trong code, dùng ở màn đăng nhập, thanh điều hướng và favicon, không tự chế logo khác): ô vuông bo góc 28/132 nền `#1A1E26`; chữ L trắng nét dày 14/132 (đi từ (38,26) xuống (38,106) rồi ngang tới (96,106), bo tròn đầu nét); ba dòng sổ màu hổ phách `#F0A840` nét 9/132 ở x=58, dài tới x=96 (y=48 và y=70) và x=82 (y=92). Chữ thương hiệu: "Learn" trắng + "Ledger" hổ phách, đậm, sát nhau; dưới logo ở màn đăng nhập có khẩu hiệu chữ hoa giãn cách: `LEARNING, ACCOUNTED FOR`.
- Token màu (định nghĩa semantic token trong CSS, component chỉ dùng token, cấm mã màu lẻ):
  - Nền: `#0D1017`, bề mặt thẻ: `#151A23`, bề mặt nổi hơn: `#1C2330`, viền: `#26303F`
  - Chữ chính: `#EDF2F7`, chữ phụ: `#A7B4C4`, chữ mờ: `#6B7B8F`
  - Nhấn chính thương hiệu (logo, nút chính, mục đang chọn): hổ phách `#F0A840`, chữ trên nút chính dùng màu tối `#1A1206`; lãi dương/tiền đã thu: xanh `#34D399`; cảnh báo hạn chót: cam `#FB923C`; nguy hiểm/quá hạn: `#F26D6D`
  - Một màu nhấn chính duy nhất, không rải cầu vồng. Tương phản chữ thường ≥ 4.5:1.
- Thang khoảng cách: 4, 8, 12, 16, 24, 32, 48. Cỡ chữ: 12, 14, 16, 18, 20, 24, 32. Bo góc thẻ 16, nút/ô nhập 12. Cấm số lẻ tự chế kiểu `w-[427px]`, `text-[13.5px]`.
- Thẻ phải có điểm nhấn: viền mảnh + bóng mềm diễn tả tầng nổi, rê chuột nhấc nhẹ 2px. Cấm: gradient tím-hồng, kính mờ tràn lan, bóng phát sáng mọi thẻ, emoji trong giao diện, icon trang trí cạnh mọi tiêu đề.
- Chuyển động có chủ đích: 150–300ms, easing chỉ định rõ (không dùng `ease` mặc định), chỉ animate `transform` + `opacity`, tôn trọng `prefers-reduced-motion`. Đổi màn có chuyển cảnh nhẹ, số liệu đếm lên khi vào Tổng quan.
- Responsive thật ở 1440 / 1024 / 768 / 390: điện thoại bảng chuyển thành thẻ, nút bấm tối thiểu 44px, không cuộn ngang.
- Copy tiếng Việt 100% trên giao diện. Cấm các từ tiếng Anh sau trên UI, dùng từ thay thế: Dashboard→Tổng quan, Login→Đăng nhập, Logout→Đăng xuất, Customer→Khách hàng, Order→Đơn hàng, Account→Tài khoản, Password→Mật khẩu, Username→Tên đăng nhập, Note→Ghi chú, Deadline→Hạn chót, Status→Trạng thái, Search→Tìm kiếm, Add→Thêm, Edit→Sửa, Delete→Xoá, Save→Lưu, Cancel→Huỷ, Copy→Sao chép, Total→Tổng, Profit→Lãi, Revenue→Doanh thu. Tên riêng Coursera, LearnLedger và khẩu hiệu thương hiệu "LEARNING, ACCOUNTED FOR" giữ nguyên tiếng Anh. Cuối cùng đọc lại từng chữ trên giao diện kiểm tra không sót tiếng Anh.

## 7. Bảo mật (ngay từ bản mock đã phải đúng thói quen)

- Đây là web chứa mật khẩu của khách: mật khẩu không bao giờ hiện sẵn, không ghi vào console, không đưa vào URL.
- Không hardcode bí mật thật nào trong code. Tài khoản mẫu ghi rõ là mẫu.
- Ghi chú trong `README.md` của frontend: giai đoạn 2 BE C# sẽ mã hoá mật khẩu khách khi lưu (AES-256-GCM, khoá ở biến môi trường máy chủ), FE chỉ nhận mật khẩu khi bấm hiện.

## 8. Do NOT

- KHÔNG làm backend, KHÔNG kết nối Supabase, KHÔNG tạo project Supabase, KHÔNG dùng plugin Supabase trong giai đoạn này (plugin đó để giai đoạn 2).
- KHÔNG push git, KHÔNG tạo nhánh, KHÔNG worktree. Làm thẳng trên `main`.
- KHÔNG dùng dữ liệu thật của bất kỳ ai. KHÔNG hỏi anh Tùng mật khẩu/tài khoản thật.
- KHÔNG để nút chết: mọi nút hiện trên giao diện phải bấm được và làm đúng việc của nó.
- KHÔNG báo "xong" bằng cảm tính: phải chạy kiểm chứng ở mục 9 và báo số/kết quả thật.

## 9. Kiểm chứng bắt buộc (chạy thật, báo kết quả thật)

1. `npm run build` xanh, TypeScript không lỗi. Báo version React/Vite/Tailwind đã cài.
2. Chạy dev server, tự mở kiểm tra: đăng nhập mẫu vào được, thêm một đơn giá 500.000 tool 120.000 thì lãi hiện đúng 380.000 và Tổng quan cộng đúng, sửa/xoá đơn chạy, hiện/che/sao chép mật khẩu chạy, tìm kiếm + lọc chạy.
3. Chụp ảnh màn hình thật: Tổng quan + Đơn hàng + Tài khoản ở khổ máy tính 1440px và điện thoại 390px, lưu vào `D:\LearnLedger\screenshots\` (thư mục này đưa vào `.gitignore`, không commit ảnh).
4. Kiểm tra không cuộn ngang ở 390px, chữ không tràn, nút bấm đủ lớn.

## 10. Commit và báo cáo cuối

- Commit toàn bộ thay đổi vào nhánh `main` tại `D:\LearnLedger` với message rõ ràng (ví dụ: `feat: LearnLedger FE mock API - tong quan, don hang, khach hang, tai khoan, thong ke`). KHÔNG push.
- Báo cáo cuối ngắn gọn gồm: đã làm những màn nào, version stack, kết quả build, kết quả kiểm chứng mục 9 (từng ý đạt/chưa đạt), đường dẫn ảnh chụp, cách chạy (`cd D:\LearnLedger\frontend`, `npm run dev`, địa chỉ local), và những chỗ còn là giả lập chờ BE thật.
