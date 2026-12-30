# Quản lý trung tâm ngoại ngữ

ASP.NET Core .NET 8, kiến trúc API → BLL → DAL → SQL Server. DAL hiện dùng Dapper; cơ chế quản lý thay đổi cấu trúc cơ sở dữ liệu bằng EF Core trong mục 2.1 của kế hoạch tổng thể chưa được triển khai.

## Chuẩn bị cơ sở dữ liệu

- Với cơ sở dữ liệu mới: chạy `sql/SQLBTL27.sql` trong SSMS hoặc `sqlcmd`. Không chạy lại tập lệnh tạo bảng trên cơ sở dữ liệu đã có dữ liệu.
- Sau đó chạy `sql/migrations/20261223_Authentication.sql`. Bản cập nhật này bổ sung cột `SecurityStamp` và bảng lưu mã đặt lại mật khẩu; chạy lại được, không xóa dữ liệu hiện có.
- Đổi `ConnectionStrings:DefaultConnection` cho phù hợp máy của bạn. Có thể dùng biến môi trường hoặc cơ chế lưu thông tin bí mật của .NET (user secrets) để cấu hình ngoài mã nguồn.

## Chạy API trên máy

Yêu cầu SDK .NET 8 hoặc mới hơn và SQL Server. Từ thư mục gốc:

```powershell
dotnet restore Code_QLTTNN/API/BTL_27.sln
dotnet run --project Code_QLTTNN/API/API --launch-profile http
```

Swagger: `http://localhost:5193/swagger`. Kiểm tra tiến trình API: `GET /health` (không kiểm tra kết nối cơ sở dữ liệu).

Trong môi trường phát triển (`Development`), nếu không cấu hình `Jwt:SigningKey`, API sinh khóa tạm trong bộ nhớ; khởi động lại API sẽ kết thúc các phiên cũ. Để giữ khóa giữa các lần chạy, đặt khóa ngẫu nhiên tối thiểu 32 byte qua cơ chế lưu thông tin bí mật của .NET hoặc biến môi trường `Jwt__SigningKey`. Không đưa khóa vào Git.

Trong môi trường triển khai, bắt buộc cấu hình `Jwt__SigningKey` và `PasswordReset__FrontendUrl` bằng địa chỉ HTTPS của trang đặt lại mật khẩu.

## Đăng ký, đăng nhập và đặt lại mật khẩu — mục 3.1

| API | Nội dung |
| --- | --- |
| `POST /api/auth/register` | Nhận `tenDangNhap`, `email`, `hoTen`, `matKhau`. Tạo tài khoản và hồ sơ học viên trong cùng giao dịch, trả `tokenTruyCap`, `ngayHetHan` và `taiKhoan`. |
| `POST /api/auth/login` | Nhận `tenDangNhap` và `matKhau`. Trả `tokenTruyCap`, `ngayHetHan` và `taiKhoan`. |
| `GET /api/auth/me` | Trả trực tiếp thông tin tài khoản của phiên hiện tại gồm `maTaiKhoan`, `tenDangNhap`, `email`, `hoTen` và `kyHieuVaiTro`. |
| `POST /api/auth/logout` | Kết thúc toàn bộ phiên đăng nhập của tài khoản. |
| `POST /api/auth/forgot-password` | Nhận `email` và trả `thongBao`. Gửi liên kết đặt lại mật khẩu nếu tài khoản hoạt động. |
| `POST /api/auth/reset-password` | Nhận `token` và `matKhauMoi`. Đổi mật khẩu, kết thúc phiên cũ, vô hiệu các liên kết đặt lại trước đó và trả `thongBao`. |

Thuộc tính C# dùng tên cột SQL như `MaTaiKhoan` và `HoTen`. JSON dùng camelCase như `maTaiKhoan` và `hoTen`. Khi dữ liệu không hợp lệ, các khóa trong `errors` cũng dùng tên trường JSON. API chỉ lưu bản băm của mật khẩu vào `MatKhauMaHoa` và không trả trường này cho người dùng.

Trong Postman, chọn **Body → raw → JSON** để gửi `Content-Type: application/json`. Dùng mẫu sau cho `POST /api/auth/register`.

```json
{
  "tenDangNhap": "hocvien01",
  "email": "hocvien01@example.test",
  "hoTen": "Nguyễn Văn An",
  "matKhau": "MatKhauViDu_2026!"
}
```

Sau khi đăng ký, gửi hai trường sau tới `POST /api/auth/login`.

```json
{
  "tenDangNhap": "hocvien01",
  "matKhau": "MatKhauViDu_2026!"
}
```

Tên đăng nhập dài 3–50 ký tự chữ/số hoặc `_ . -`; mật khẩu dài 12–128 ký tự. Email và tên đăng nhập được chuẩn hóa về chữ thường. Người tự đăng ký luôn nhận vai trò `STUDENT`; tạo tài khoản giáo viên/quản trị viên và phân quyền chức năng thuộc mục 3.2.

Trong Swagger, gọi API đăng nhập rồi dán giá trị `tokenTruyCap` vào nút **Authorize**. Với công cụ HTTP khác, gửi tiêu đề yêu cầu `Authorization: Bearer <tokenTruyCap>`. Mã truy cập mặc định có hiệu lực 30 phút. API kiểm tra lại trạng thái và vai trò tài khoản ở mỗi yêu cầu đã xác thực.

API giới hạn tổng cộng 20 yêu cầu xác thực/phút/IP. Khi triển khai nhiều bản sao hoặc qua máy chủ chuyển tiếp yêu cầu (reverse proxy), cần cấu hình địa chỉ IP của máy chủ chuyển tiếp tin cậy và giới hạn phân tán phù hợp.

## Phân quyền theo màn hình và hành động — mục 3.2

Khi cài mới, tự đăng ký một tài khoản dành riêng cho quản trị viên. Trong SSMS, chọn cơ sở dữ liệu `QLTrungTamNgoaiNgu` và mở [tập lệnh khởi tạo quản trị viên](sql/KhoiTaoQuanTriVien.sql). Thay ba giá trị `NULL` ở đầu cửa sổ truy vấn bằng `maTaiKhoan`, `tenDangNhap` và `email` trong `taiKhoan` của phản hồi đăng ký. Đặt hai chuỗi trong dấu nháy đơn. Chạy một lần và đăng nhập lại. Nếu đã có quản trị viên, dùng tài khoản đó để tạo các tài khoản tiếp theo.

Gửi JWT trong tiêu đề `Authorization`. API `GET /api/auth/quyen` trả `kyHieuVaiTro` và `manHinh`. Mỗi khóa của `manHinh` là tên màn hình, mỗi giá trị là danh sách hành động. Ví dụ, giáo viên có `LopHoc` với hai hành động `Xem` và `XemDanhSachHocVien`. API kiểm tra quyền ở mỗi yêu cầu.

| API | Quyền truy cập |
| --- | --- |
| `GET /api/lop-hoc` | Quản trị viên xem tất cả lớp chưa xóa. Giáo viên xem lớp được phân công. Học viên xem lớp đã ghi danh ở trạng thái Đang học hoặc Hoàn thành. |
| `GET /api/lop-hoc/{maLop}/hoc-vien` | Quản trị viên và giáo viên được phân công. Dùng khóa số `maLop`. |
| `GET /api/tai-khoan/vai-tro` | Quản trị viên lấy ba vai trò `ADMIN`, `TEACHER`, `STUDENT`. |
| `GET /api/tai-khoan?tuKhoa=an&trang=1&kichThuocTrang=20` | Quản trị viên tìm theo tên đăng nhập, họ tên hoặc email. Mỗi trang tối đa 100 tài khoản. |
| `POST /api/tai-khoan` | Quản trị viên tạo tài khoản theo mẫu bên dưới. |
| `PUT /api/tai-khoan/{maTaiKhoan}` | Quản trị viên cập nhật thông tin và vai trò bằng mẫu bên dưới, bỏ trường `matKhau`. |
| `PATCH /api/tai-khoan/{maTaiKhoan}/trang-thai` | Quản trị viên gửi `{"dangHoatDong":false}` để khóa hoặc `{"dangHoatDong":true}` để mở khóa. |

Ví dụ tạo giáo viên bằng `POST /api/tai-khoan`

```json
{
  "tenDangNhap": "giaovien01",
  "email": "giaovien01@example.test",
  "hoTen": "Nguyễn An",
  "kyHieuVaiTro": "TEACHER",
  "matKhau": "MatKhauViDu_2026!"
}
```

Giáo viên và học viên cần họ tên khi tạo tài khoản. Quản trị viên dùng tên đăng nhập làm tên hiển thị. Khi đổi vai trò, hệ thống giữ liên kết với hồ sơ cũ và tạo hồ sơ theo vai trò mới nếu chưa có. Khi cập nhật tài khoản hoặc đổi trạng thái, người dùng cần đăng nhập lại và các liên kết đặt lại mật khẩu cũ hết hiệu lực. Quản trị viên không thể tự khóa hoặc tự hạ quyền.

API trả `401` khi thiếu JWT hoặc phiên đã hết hiệu lực, `403` khi vai trò không được thực hiện hành động và `404` khi giáo viên yêu cầu danh sách của lớp ngoài phạm vi được phân công.

## Email và Docker Compose

Chạy MailHog bằng Docker Desktop để đọc email trong môi trường phát triển:

```powershell
Set-Location Code_QLTTNN/API
docker compose up -d mailhog
```

Giao diện MailHog: `http://localhost:8025`; SMTP: `localhost:1025`. API chạy trên máy đã dùng cấu hình SMTP này. Gọi API quên mật khẩu (`forgot-password`), mở email trong MailHog và bấm liên kết để nhập mật khẩu mới. Liên kết chỉ dùng một lần, mặc định hết hạn sau 15 phút. API trả cùng thông báo cho email tồn tại và không tồn tại, không trả mã đặt lại mật khẩu qua HTTP.

Để chạy toàn bộ môi trường phát triển:

```powershell
Set-Location Code_QLTTNN/API
Copy-Item .env.example .env
docker compose up -d --build
```

API: `http://localhost:8080/swagger`. Sau khi SQL Server sẵn sàng, chạy các tập lệnh SQL nêu trên vào SQL Server của Compose (`localhost,1433`, tài khoản/phần mật khẩu trong `docker-compose.yml`). Compose hiện chưa tự tạo cấu trúc cơ sở dữ liệu. `.env` cấu hình địa chỉ trang đặt lại mật khẩu và khóa JWT riêng cho môi trường phát triển.

Với SMTP thật, cấu hình `Mail__Host`, `Mail__Port` (ví dụ 587), `Mail__UseStartTls=true`, `Mail__From`, `Mail__Username`, `Mail__Password` qua môi trường triển khai.

## Kiểm thử

```powershell
dotnet test Code_QLTTNN/API/BTL_27.sln --configuration Release
```

Các bài kiểm thử HTTP/SMTP chạy độc lập. Muốn chạy cả kiểm thử cơ sở dữ liệu, đặt chuỗi kết nối đến SQL Server kiểm thử; tài khoản cần quyền tạo và xóa cơ sở dữ liệu:

```powershell
$env:QLTTNN_TEST_SQL_CONNECTION = 'Server=.\SQLEXPRESS;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test Code_QLTTNN/API/BTL_27.sln --configuration Release
```

Bộ kiểm thử tạo cơ sở dữ liệu riêng `QLTTNN_AuthTests_<guid>`, kiểm tra các tập lệnh khởi tạo, cập nhật cấu trúc và các API rồi xóa cơ sở dữ liệu riêng đó. Nếu không cấu hình biến này, các bài kiểm thử SQL được đánh dấu bỏ qua. GitHub Actions đã cấu hình SQL Server riêng để chạy đầy đủ các bài kiểm thử.

Quy trình `.github/workflows/ci.yml` khôi phục thư viện, biên dịch với cấu hình `Release` và chạy kiểm thử khi đẩy mã hoặc tạo yêu cầu hợp nhất vào nhánh `main`. Quy trình tạo ảnh Docker ở cả hai sự kiện và chỉ đẩy ảnh lên GHCR khi đẩy mã vào `main`. Bước tiếp theo là giao diện AngularJS và trình đơn theo vai trò (3.3).
