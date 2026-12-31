# LearnLedger API

ASP.NET Core 10 Minimal API, EF Core và Npgsql. Thư mục `src/Api` chứa các nhóm endpoint trong `Features`, mô hình và migration trong `Data`, xác thực và mã hoá trong `Security`. Thư mục `src/Api.Tests` chứa xUnit và kiểm thử HTTP.

## Chạy local

Cần .NET SDK 10. Chạy lệnh từ thư mục `backend`. Trên máy đã cài SDK theo tài khoản Windows, thêm `$HOME\.dotnet` vào đầu PATH nếu `dotnet --version` vẫn báo phiên bản cũ.

| Biến môi trường | Cách thiết lập |
| --- | --- |
| `DATABASE_URL` | Chuỗi kết nối dạng Npgsql với Host, Port, Database, Username và Password. Dùng Supabase Session pooler cổng 5432 với role riêng của API. |
| `CREDENTIAL_KEY` | Base64 của đúng 32 byte ngẫu nhiên. Sao lưu an toàn trước khi lưu dữ liệu. Thay khoá phải giải mã và mã hoá lại dữ liệu cũ. |
| `DATA_PROTECTION_KEY` | Base64 của 32 byte ngẫu nhiên, độc lập với CREDENTIAL_KEY. Giữ cố định giữa các lần deploy và replica cùng môi trường. Thay khóa sẽ kết thúc mọi phiên. |
| `RESEND_API_KEY` | Khi có khóa, ưu tiên gửi qua Resend. |
| `RESEND_FROM` | Địa chỉ gửi đã xác minh, bắt buộc khi dùng Resend. |
| `GMAIL_USERNAME` | Địa chỉ tài khoản Gmail khi không cấu hình Resend. |
| `GMAIL_APP_PASSWORD` | Mật khẩu ứng dụng của tài khoản Gmail, chỉ cấp qua môi trường máy chủ. |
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

Đã áp dụng InitialLedger, MultiUser và EmailOtp. MultiUser dừng nếu ba bảng nghiệp vụ có dữ liệu cũ. Cần lập ánh xạ chủ sở hữu đã xác minh trước khi chuyển một DB có dữ liệu. Với DB mới, quản trị viên cần tạo role đăng nhập `learnledger_api` có mật khẩu ngẫu nhiên riêng, không có quyền quản trị, tạo DB, tạo role hoặc bỏ qua RLS. Chạy migration bằng tài khoản chủ schema. Không dùng tài khoản chủ schema để chạy API. Role ứng dụng chỉ được SELECT, INSERT và UPDATE trên users và ba bảng nghiệp vụ, có RLS riêng và không có quyền DELETE. Không cấp quyền cho client Supabase.

```powershell
dotnet tool restore
dotnet ef migrations script --project src/Api --no-transactions -o obj/initial.sql
```

Áp dụng script ban đầu trong một giao dịch trên DB trống. Với thay đổi sau này, truyền tên migration trước và sau khi xuất script. Ứng dụng không tự chạy migration khi khởi động.

## Hợp đồng HTTP

Các API dữ liệu và logout yêu cầu cookie phiên. Gửi JSON camelCase, ID dạng UUID, ngày dạng YYYY-MM-DD và tiền nguyên VND. Khi dùng trình duyệt cần gửi credentials. Phiên có thời hạn 8 giờ, vẫn hợp lệ sau khi khởi động lại với cùng DATA_PROTECTION_KEY và môi trường. Cookie dùng TicketDataFormat với AES-256-GCM, khóa dẫn xuất theo môi trường. Mỗi yêu cầu vẫn kiểm tra phiên bản phiên trong DB. Production dùng HttpOnly, Secure, SameSite=None. Khi nối FE cần kiểm tra chính sách cookie bên thứ ba trên trình duyệt đích.

| Phương thức | Đường dẫn | Kết quả |
| --- | --- | --- |
| POST | /api/auth/register | email, password, displayName. Trả 202 và message chung kể cả khi email trùng |
| POST | /api/auth/verify-email | email, otp. Thành công trả 204 |
| POST | /api/auth/resend-verification | email. Trả 202 và message chung |
| POST | /api/auth/forgot-password | email. Trả 202 và message chung |
| POST | /api/auth/reset-password | email, otp, newPassword. Trả 204 và vô hiệu hóa toàn bộ phiên cũ |
| POST | /api/auth/login | email, password. Trả 200 kèm phiên như /me. Sai thông tin hoặc chưa xác thực trả 401 chung |
| POST | /api/auth/logout | Xoá cookie |
| GET | /api/auth/me | 200 với authenticated và user, kể cả khi chưa đăng nhập |
| GET, POST | /api/customers | Danh sách, tạo khách |
| GET, PUT, DELETE | /api/customers/{id} | Chi tiết gồm credentials và orders, cập nhật, xoá mềm cả khách và dữ liệu liên quan |
| GET, POST | /api/credentials | Danh sách, tạo tài khoản |
| PUT, DELETE | /api/credentials/{id} | Cập nhật, xoá mềm và bỏ liên kết đơn |
| GET | /api/credentials/{id}/password | JSON chỉ gồm trường password. Không lưu cache |
| GET, POST | /api/orders | Danh sách, tạo đơn |
| PUT, DELETE | /api/orders/{id} | Cập nhật, xoá mềm |
| GET | /api/dashboard/summary | current, previous, months, allProfit, due, working, urgent |
| GET | /health | 200 khi API hoạt động |

### Luồng tài khoản cho frontend

- Có 23 endpoint API và một endpoint health. Gửi JSON với `credentials: "include"`. Đăng nhập bằng email thay cho username quản trị cũ. Email tối đa 254 ký tự, bỏ khoảng trắng hai đầu và chuyển chữ thường. Tên hiển thị từ 1 đến 100 ký tự. Mật khẩu mới từ 12 đến 1024 ký tự, không được toàn khoảng trắng, được băm bằng PasswordHasher PBKDF2 với 210.000 vòng.
- Sau khi đăng ký, nhập OTP từ email và gửi `email`, `otp` đến `POST /api/auth/verify-email`. Khi cần mã mới, gọi `POST /api/auth/resend-verification` với email. Sau khi xác thực thành công, người dùng đăng nhập bằng mật khẩu.
- Để đặt lại mật khẩu, gọi `POST /api/auth/forgot-password` với email, kể cả khi yêu cầu gửi lại. Gửi `email`, `otp`, `newPassword` đến `POST /api/auth/reset-password`. Khi nhận 204, chuyển về đăng nhập. Phiên cũ mất hiệu lực.
- `otp` là **chuỗi đúng 6 chữ số ASCII**, giữ cả số 0 ở đầu. Không đưa OTP vào URL, log hay hệ thống phân tích. Mỗi mã có hạn 10 phút, chỉ dùng một lần và bị thay thế khi phát hành mã mới. DB chỉ lưu HMAC-SHA256 ràng buộc người dùng, mục đích, thời hạn và mã. Khóa HMAC được dẫn xuất riêng bằng HKDF từ CREDENTIAL_KEY.
- FE đếm ngược 60 giây sau yêu cầu gửi. Mỗi luồng cho phép tối đa 4 thư trong cửa sổ trượt 15 phút, gồm thư đầu và 3 lần gửi lại. Trong thời gian chờ, khi vượt hạn mức gửi theo tài khoản, khi đang khóa OTP hoặc email không phù hợp, server vẫn trả 202 chung và không tạo thư. Giới hạn IP độc lập có thể trả 429.
- Mã sai, hết hạn hoặc đã dùng trả 400 chung. Sau 5 lần nhập sai mã đúng định dạng, khóa nhập OTP của tài khoản 5 phút, kể cả nhập mã đúng. Khi khóa trả 429 kèm `retryAfterSeconds` và `Retry-After`. Gửi lại không xóa số lần sai. Hai endpoint kiểm tra OTP dùng chung hạn mức 20 yêu cầu/phút/IP. Khóa OTP độc lập với khóa đăng nhập.
- Phản hồi login và me có dạng `{ "authenticated": true, "user": { "id": "…", "email": "…", "displayName": "…", "emailVerified": true } }`. Khi chưa đăng nhập, me trả `{ "authenticated": false, "user": null }`. API dữ liệu trả 401 khi phiên thiếu hoặc hết hiệu lực.
- Server lấy ownerId từ phiên đã xác minh. Không gửi ownerId từ FE. EF Core lọc theo chủ và deletedAt, khóa ngoại ghép ngăn liên kết khác chủ. ID thuộc người khác trả 404, kể cả khi xem mật khẩu hoặc gắn tài khoản vào đơn. Dashboard và các danh sách chỉ chứa dữ liệu của người đang đăng nhập. RLS giới hạn role truy cập schema, phân quyền người dùng nằm ở API.
- Thư gửi dưới tên LearnLedger, gồm HTML có logo dựng bằng bảng HTML và CSS inline để hiển thị cả khi chặn ảnh và bản chữ thường. Có khóa Resend thì dùng Resend. Khi thiếu khóa, dùng Gmail SMTP qua smtp.gmail.com cổng 587 với STARTTLS bắt buộc. Không tự đổi nhà cung cấp sau lỗi gửi. Ngoài Development, thiếu cả hai cấu hình sẽ dừng khởi động. Cấu hình dở dang cũng gây lỗi.
- Trong Development khi không cấu hình nhà cung cấp, mở thư .eml tại `%LOCALAPPDATA%\LearnLedger\DevMail` trên Windows. Bảo vệ và xóa thư thử sau khi dùng. Không ghi OTP vào log. Khi dùng nhà cung cấp thật, hàng đợi trong bộ nhớ chứa tối đa 256 thư. HTTP 202 không bảo đảm đã giao thư. Khi tiến trình dừng, hàng đợi đầy hoặc gửi lỗi, yêu cầu mã mới sau thời gian chờ.

### Đếm ngược khi đăng nhập bị khóa

Với `POST /api/auth/login`, bốn lần sai đầu trả 401 chung. Lần sai liên tiếp thứ năm từ cùng IP trả **429** với header `Retry-After: 10` và JSON sau.

```json
{
  "retryAfterSeconds": 10,
  "message": "Nhập sai nhiều lần, thử lại sau 10 giây."
}
```

- Trong 10 giây khóa, cả mật khẩu đúng cũng trả 429. Header, trường số nguyên `retryAfterSeconds` và thông báo cùng dùng số giây còn lại làm tròn lên. Sau 3,2 giây, cả ba giá trị đều là 7 giây. Thử lại không kéo dài khóa và không tính vào hạn mức đăng nhập theo phút.
- FE nên dùng `retryAfterSeconds` để tính thời điểm mở lại nút đăng nhập, cập nhật đếm ngược tại máy và không gọi API mỗi giây. Nếu nhận 429 mới, dùng giá trị mới từ server. Không phân tích chuỗi thông báo.
- Đúng mốc 10 giây, khóa tự hết và bộ đếm sai bắt đầu lại. Đăng nhập thành công cũng xóa bộ đếm. Hai lần sai cách nhau từ 5 phút trở lên thuộc hai chuỗi khác nhau.
- Hạn mức độc lập 10 yêu cầu/phút/IP vẫn áp dụng cho đăng nhập ngoài thời gian khóa. Nếu vượt hạn mức, 429 trả thông báo chung và thời gian chờ thực tế trong `retryAfterSeconds` và `Retry-After`, có thể dài hơn 10 giây. Các API dữ liệu không dùng hạn mức này.

### Dữ liệu nghiệp vụ

POST tạo trả 201, PUT trả 200, DELETE trả 204. Bản đã xoá trả 404. Không có mật khẩu hay bản mã trong danh sách, chi tiết khách và phản hồi ghi tài khoản. PUT tài khoản bỏ trống mật khẩu sẽ giữ mật khẩu cũ. Mật khẩu khách dùng AES-256-GCM với nonce ngẫu nhiên 12 byte, tag 16 byte và ID tài khoản làm dữ liệu xác thực bổ sung.

Đơn chấp nhận credentialId, completedDate rỗng hoặc null. Số tiền từ 0 đến 999.999.999.999 đồng theo giới hạn 12 chữ số của giao diện. `chua-thu` và `da-thu-du` tự tính số thu nếu thiếu, từ chối giá trị mâu thuẫn. `da-coc` yêu cầu lớn hơn 0 và nhỏ hơn giá. Trạng thái `xong` độc lập với thanh toán. Lỗi dữ liệu trả 400 kèm message tiếng Việt. Thống kê theo ngày nhận, tháng hiện tại tính theo UTC+7. Bỏ đơn huỷ và bản đã xoá. Danh sách sắp tới hạn gồm cả đơn quá hạn chưa xong như FE.

## Bảo mật và vận hành

- Production chuyển hướng HTTP sang HTTPS (308) và đặt HSTS một năm trên HTTPS. Riêng `/health` cho phép kiểm tra nội bộ qua HTTP. Sau reverse proxy, kiểm tra `X-Forwarded-Proto` và `X-Forwarded-For` từ đúng proxy tin cậy trước khi mở dịch vụ để tránh vòng lặp chuyển hướng hoặc dùng chung IP. Ứng dụng chỉ đọc một bước chuyển tiếp. Development cho phép HTTP local với SameSite=Lax.
- Server xác minh người dùng, trạng thái xác thực email và phiên bản phiên từ DB ở mỗi yêu cầu có cookie. JSON tối đa 64 KiB và 12 tầng, không nhận thuộc tính trùng. Tên khách tối đa 160, liên hệ 320, nền tảng 100, tên đăng nhập 254, mật khẩu 1024, tên môn 250 và ghi chú 4000 ký tự. Truy vấn nghiệp vụ dùng LINQ của EF Core.
- Đăng ký, gửi lại xác thực và quên mật khẩu giới hạn riêng 5 yêu cầu/phút/IP cho từng endpoint. Login áp dụng quy tắc đếm ngược ở trên. Trạng thái ở bộ nhớ từng tiến trình, mất khi khởi động lại, không chia sẻ giữa các replica. Không khoá các phiên đang hoạt động.
- Nhật ký ứng dụng chỉ nhận mẫu sự kiện kiểm soát trong nhóm LearnLedger, không ghi nội dung HTTP, cookie, tham số SQL hay chuỗi kết nối. Proxy và hệ thống giám sát bên ngoài cần cấu hình riêng để không lưu dữ liệu nhạy cảm.

## Kiểm thử và Docker

`dotnet test` mặc định chạy với SQLite trong bộ nhớ, không cần tài khoản thật. Kịch bản live bên dưới mở Kestrel local trên cổng tạm và dùng PostgreSQL đã cấu hình. Chỉ chạy với DB kiểm thử. Kịch bản tạo người dùng riêng có email dạng ll-qa-{UUID không dấu gạch}@example.invalid và dùng hộp thư giả lập. Quản trị viên cần dọn các bản ghi thử theo đúng ID sau khi chạy.

```powershell
$env:LEARNLEDGER_LIVE_TEST = '1'
try { dotnet test --filter 'FullyQualifiedName~AllEndpoints|FullyQualifiedName~UserFlows' }
finally { Remove-Item Env:LEARNLEDGER_LIVE_TEST }
```

Để đo HTTP với dữ liệu thử trên, đặt thêm `LEARNLEDGER_TIMING=1`, chạy test live với `-c Release --logger "console;verbosity=detailed"`. Mỗi API chạy 3 lượt làm nóng và 30 lượt đo tuần tự, tính tới khi đọc hết nội dung HTTP. Xem các dòng TIMING cho trung vị và p95.

## Triển khai Render

Tạo Web Service Docker từ nhánh `main`, với Root Directory là `backend`, Dockerfile là `./Dockerfile`, build context là `.` và Health Check Path là `/health`. Có thể chạy `docker build -t learnledger-api .` trong thư mục `backend` để kiểm tra bản dựng.

Đặt `DATABASE_URL`, `CREDENTIAL_KEY`, `DATA_PROTECTION_KEY` và `CORS_ORIGINS` trong môi trường của dịch vụ. Origin production duy nhất là `https://learnledger-theta.vercel.app`. Giữ nguyên hai khóa qua các lần triển khai. Không đưa tệp môi trường vào Docker image.

[Render xử lý TLS tại bộ cân bằng tải](https://render.com/docs/web-services#tls-termination). Khi Render tự cấp `RENDER=true` và `RENDER_EXTERNAL_HOSTNAME`, ứng dụng nhận diện HTTPS trên đúng tên miền công khai đó. Không dùng địa chỉ IP do trình duyệt tự khai báo để tính giới hạn đăng nhập. Sau triển khai, kiểm tra `GET /health` trả 200, `GET /api/auth/me` trả 200 kèm `authenticated=false` khi chưa có cookie, và `GET /api/orders` trả 401. Các yêu cầu HTTPS này không được chuyển hướng lặp.

[Render Free chặn SMTP trên cổng 587](https://render.com/docs/free). Để gửi OTP từ gói này, đặt `RESEND_API_KEY` và `RESEND_FROM` đã xác minh để dùng HTTPS. Riêng `GMAIL_USERNAME` và `GMAIL_APP_PASSWORD` chỉ dùng được khi môi trường cho phép kết nối SMTP. Phải kiểm tra OTP trong hộp thư thật vì phản hồi 202 không xác nhận thư đã đến.
