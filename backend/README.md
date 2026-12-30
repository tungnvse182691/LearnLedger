# LearnLedger API

ASP.NET Core 10 Minimal API, EF Core và Npgsql. Thư mục `src/Api` chứa các nhóm endpoint trong `Features`, mô hình và migration trong `Data`, xác thực và mã hoá trong `Security`. Thư mục `src/Api.Tests` chứa xUnit và kiểm thử HTTP.

## Chạy local

Cần .NET SDK 10. Chạy lệnh từ thư mục `backend`. Trên máy đã cài SDK theo tài khoản Windows, thêm `$HOME\.dotnet` vào đầu PATH nếu `dotnet --version` vẫn báo phiên bản cũ.

| Biến môi trường | Cách thiết lập |
| --- | --- |
| `DATABASE_URL` | Chuỗi kết nối dạng Npgsql với Host, Port, Database, Username và Password. Dùng Supabase Session pooler cổng 5432 với role riêng của API. |
| `CREDENTIAL_KEY` | Base64 của đúng 32 byte ngẫu nhiên. Sao lưu an toàn trước khi lưu dữ liệu. Thay khoá phải giải mã và mã hoá lại dữ liệu cũ. |
| `ADMIN_USERNAME` | Tên người quản trị duy nhất. |
| `ADMIN_PASSWORD` | Mật khẩu ngẫu nhiên dài ít nhất 12 ký tự. Khi khởi động ứng dụng băm bằng PasswordHasher của .NET với PBKDF2. |
| `CORS_ORIGINS` | Các origin cách nhau bằng dấu phẩy. Production chỉ dùng https://learnledger-theta.vercel.app. Development có thể thêm http://localhost:5173. |
| `ASPNETCORE_ENVIRONMENT` | Development khi chạy HTTP local, Production trên Render. |
| `PORT` | Render tự cấp. Nếu không có, dùng cấu hình URL của ASP.NET Core. |
| `TRUSTED_PROXIES` | Tuỳ chọn. Danh sách IP proxy trực tiếp, cách nhau bằng dấu phẩy. Chỉ thêm địa chỉ đã xác minh khi chạy sau proxy kết thúc TLS. |

File `.env` local không được gửi vào Git hoặc Docker. Ứng dụng đọc cấu hình từ môi trường. Nạp file dạng mỗi dòng một cặp tên và giá trị bằng PowerShell như sau.

```powershell
$env:DOTNET_ROOT = "$HOME\.dotnet"
$env:Path = "$env:DOTNET_ROOT;$env:Path"
Get-Content .env | ForEach-Object {
    $pair = $_.Split('=', 2)
    [Environment]::SetEnvironmentVariable($pair[0], $pair[1], 'Process')
}
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Api --urls http://localhost:5168
```

## PostgreSQL

Project Supabase `learnledger` dùng schema riêng `learnledger`. Kết nối Supabase kiểm tra máy chủ bằng VerifyFull và [chứng chỉ CA công khai của Supabase](https://supabase-downloads.s3-ap-southeast-1.amazonaws.com/prod/ssl/prod-ca-2021.crt) trong `src/Api/supabase-ca.crt`. Đây là chứng chỉ công khai, không chứa khoá riêng.

Migration đầu tiên đã được áp dụng. Với DB mới, quản trị viên cần tạo role đăng nhập `learnledger_api` có mật khẩu ngẫu nhiên riêng, không có quyền quản trị, tạo DB, tạo role hoặc bỏ qua RLS. Chạy migration bằng tài khoản chủ schema. Không dùng tài khoản chủ schema để chạy API. Role ứng dụng chỉ được SELECT, INSERT và UPDATE trên ba bảng nghiệp vụ, có RLS riêng và không có quyền DELETE. Không cấp quyền cho client Supabase.

```powershell
dotnet tool restore
dotnet ef migrations script --project src/Api --no-transactions -o obj/initial.sql
```

Áp dụng script ban đầu trong một giao dịch trên DB trống. Với thay đổi sau này, truyền tên migration trước và sau khi xuất script. Ứng dụng không tự chạy migration khi khởi động.

## Hợp đồng HTTP

Tất cả đường dẫn dưới đây trừ health và auth yêu cầu cookie phiên. Gửi JSON camelCase, ID dạng UUID, ngày dạng YYYY-MM-DD và tiền nguyên VND. Khi dùng trình duyệt cần gửi credentials. Phiên có thời hạn 8 giờ, mất hiệu lực khi tiến trình khởi động lại do khoá bảo vệ cookie nằm trong bộ nhớ. Production dùng HttpOnly, Secure, SameSite=None. Khi nối FE cần kiểm tra chính sách cookie bên thứ ba trên trình duyệt đích.

| Phương thức | Đường dẫn | Kết quả |
| --- | --- | --- |
| POST | /api/auth/login | Nhận username và password, sai trả 401 |
| POST | /api/auth/logout | Xoá cookie |
| GET | /api/auth/me | Trạng thái authenticated |
| GET, POST | /api/customers | Danh sách, tạo khách |
| GET, PUT, DELETE | /api/customers/{id} | Chi tiết gồm credentials và orders, cập nhật, xoá mềm cả khách và dữ liệu liên quan |
| GET, POST | /api/credentials | Danh sách, tạo tài khoản |
| PUT, DELETE | /api/credentials/{id} | Cập nhật, xoá mềm và bỏ liên kết đơn |
| GET | /api/credentials/{id}/password | JSON chỉ gồm trường password. Không lưu cache |
| GET, POST | /api/orders | Danh sách, tạo đơn |
| PUT, DELETE | /api/orders/{id} | Cập nhật, xoá mềm |
| GET | /api/dashboard/summary | current, previous, months, allProfit, due, working, urgent |
| GET | /health | 200 khi API hoạt động |

Có 18 endpoint nghiệp vụ và một endpoint health. POST tạo trả 201, PUT trả 200, DELETE trả 204. Bản đã xoá trả 404. Không có mật khẩu hay bản mã trong danh sách, chi tiết khách và phản hồi ghi tài khoản. PUT tài khoản bỏ trống mật khẩu sẽ giữ mật khẩu cũ. Mật khẩu khách dùng AES-256-GCM với nonce ngẫu nhiên 12 byte, tag 16 byte và ID tài khoản làm dữ liệu xác thực bổ sung.

Đơn chấp nhận credentialId, completedDate rỗng hoặc null. Số tiền từ 0 đến 999.999.999.999 đồng theo giới hạn 12 chữ số của giao diện. `chua-thu` và `da-thu-du` tự tính số thu nếu thiếu, từ chối giá trị mâu thuẫn. `da-coc` yêu cầu lớn hơn 0 và nhỏ hơn giá. Trạng thái `xong` độc lập với thanh toán. Lỗi dữ liệu trả 400 kèm message tiếng Việt. Thống kê theo ngày nhận, tháng hiện tại tính theo UTC+7. Bỏ đơn huỷ và bản đã xoá. Danh sách sắp tới hạn gồm cả đơn quá hạn chưa xong như FE.

## Bảo mật và vận hành

- Production chuyển hướng HTTP sang HTTPS (308) và đặt HSTS một năm trên HTTPS. Riêng `/health` cho phép kiểm tra nội bộ qua HTTP. Sau reverse proxy, kiểm tra `X-Forwarded-Proto` và `X-Forwarded-For` từ đúng proxy tin cậy trước khi mở dịch vụ để tránh vòng lặp chuyển hướng hoặc dùng chung IP. Ứng dụng chỉ đọc một bước chuyển tiếp. Development cho phép HTTP local với SameSite=Lax.
- Chỉ login, trạng thái phiên và health cho phép truy cập ẩn danh. Các API khác kiểm tra danh tính quản trị từ cookie ở server. JSON tối đa 64 KiB và 12 tầng, không nhận thuộc tính trùng. Tên khách tối đa 160, liên hệ 320, nền tảng 100, tên đăng nhập 254, mật khẩu 1024, tên môn 250 và ghi chú 4000 ký tự. Truy vấn nghiệp vụ dùng LINQ của EF Core.
- Chỉ login giới hạn 10 yêu cầu/phút/IP. Sau 5 lần sai liên tiếp cách nhau dưới 5 phút, IP bị chặn 5 phút (429 kèm Retry-After). Thành công đặt lại bộ đếm sai. Trạng thái ở bộ nhớ từng tiến trình, mất khi khởi động lại, không chia sẻ giữa các replica. Không khoá các phiên đang hoạt động.
- Nhật ký ứng dụng chỉ nhận mẫu sự kiện kiểm soát trong nhóm LearnLedger, không ghi nội dung HTTP, cookie, tham số SQL hay chuỗi kết nối. Proxy và hệ thống giám sát bên ngoài cần cấu hình riêng để không lưu dữ liệu nhạy cảm.

## Kiểm thử và Docker

`dotnet test` mặc định chạy với SQLite trong bộ nhớ, không cần tài khoản thật. Kịch bản live bên dưới mở Kestrel local trên cổng tạm và dùng PostgreSQL đã cấu hình. Chỉ chạy trên sổ trống dùng để kiểm thử. Kịch bản tạo dữ liệu có dấu LL-QA- và xoá mềm sau khi chạy, quản trị viên cần kiểm tra và dọn dữ liệu thử sau đó.

```powershell
$env:LEARNLEDGER_LIVE_TEST = '1'
try { dotnet test --filter 'FullyQualifiedName~AllEndpoints' }
finally { Remove-Item Env:LEARNLEDGER_LIVE_TEST }
```

Để đo HTTP với dữ liệu thử trên, đặt thêm `LEARNLEDGER_TIMING=1`, chạy test live với `-c Release --logger "console;verbosity=detailed"`. Mỗi API chạy 3 lượt làm nóng và 30 lượt đo tuần tự, tính tới khi đọc hết nội dung HTTP. Xem các dòng TIMING cho trung vị và p95.

Docker dùng build context là thư mục `backend`. Chạy `docker build -t learnledger-api .` khi Docker đang hoạt động. Khi triển khai Render sau này đặt health check là `/health`, cung cấp các biến ở trên và chỉ dùng origin production. Chưa nối frontend, chưa triển khai Render.
