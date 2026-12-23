# Tiến độ đối chiếu kế hoạch tổng thể

Cập nhật ngày 23/12/2026, theo `BT27_Master_Plan_Buoi1_(Final).xlsx`, trang tính `Plan`.

| Mục | Kết quả đã xác minh | Phần còn lại |
| --- | --- | --- |
| 2.3 — CI/CD đơn giản | Quy trình biên dịch/kiểm thử và Docker đã chạy thành công trên GitHub ở commit `87b60c5`, lần chạy `51360272774`; ảnh Docker được đẩy lên GHCR. | Quy trình vừa được bổ sung SQL Server để chạy kiểm thử tích hợp; thay đổi mới cần đẩy lên GitHub và kiểm tra lần CI tiếp theo. |
| 3.1 — Phần máy chủ đăng ký/đăng nhập JWT, đặt lại mật khẩu | Đã triển khai API, băm mật khẩu bằng thư viện ASP.NET Core, JWT, đăng xuất, email đặt lại mật khẩu, trang đặt lại mật khẩu và bản cập nhật cấu trúc SQL. Biên dịch/xuất bản thành công; 18/18 bài kiểm thử HTTP/SQL Server/SMTP đạt, không bỏ qua bài nào. Đã cập nhật cấu trúc QLTrungTamNgoaiNgu trên SQLEXPRESS cục bộ. | Chạy tập lệnh cập nhật cấu trúc trên mỗi cơ sở dữ liệu triển khai mới; cấu hình SMTP/JWT/địa chỉ trang theo môi trường. Kiểm tra giao diện MailHog khi Docker Desktop chạy. |
| 3.2 — Phân quyền theo màn hình/hành động | JWT mang vai trò từ cơ sở dữ liệu; người tự đăng ký chỉ có vai trò STUDENT. Phiên bị từ chối khi tài khoản bị khóa/xóa hoặc vai trò thay đổi. | Chưa triển khai API quản lý tài khoản/vai trò và các chính sách phân quyền cho chức năng nghiệp vụ, phạm vi lớp/học viên. |
| 3.3 — Giao diện AngularJS | Chưa triển khai màn hình đăng nhập/trình đơn theo vai trò. | Là đầu việc tiếp theo sau phần phân quyền trên máy chủ. |
| 3.4 — Nhật ký hệ thống, xóa mềm | Có cấu trúc SQL từ trước; xác thực đã loại tài khoản bị xóa mềm. | Chưa có cơ chế ghi nhật ký và xóa mềm cho các thực thể nghiệp vụ. |
| 3.5 — Ghi nhật ký, kiểm tra tình trạng hoạt động | Đã thêm `/health` để kiểm tra API đang hoạt động và xử lý lỗi tập trung cho API mới. | Chưa hoàn thiện ghi nhật ký có cấu trúc và kiểm tra mức độ sẵn sàng của cơ sở dữ liệu/Redis. |
| 13.1–13.2 — Kiểm thử và độ bao phủ | Đã khởi tạo dự án `API.Tests`; có bài kiểm thử HTTP, SMTP cục bộ và luồng xác thực trên cơ sở dữ liệu SQL riêng. | Chưa kiểm thử các nghiệp vụ chưa triển khai; chưa đo hoặc đạt mục tiêu bao phủ kiểm thử 30–40% toàn hệ thống. |

Hướng dẫn chạy và cấu hình nằm trong `README.md` ở thư mục gốc. Các phần 2.1 (quản lý thay đổi cấu trúc bằng EF Core) và 2.2 (xác minh toàn bộ Compose) giữ nguyên trạng thái cũ; không đánh dấu hoàn thành từ kết quả kiểm thử phần xác thực.
