-- Chạy thủ công một lần trong QLTrungTamNgoaiNgu sau khi tự đăng ký tài khoản quản trị.
-- Điền đúng ba giá trị lấy từ phản hồi đăng ký của chính bạn.
DECLARE @MaTaiKhoan BIGINT = NULL;
DECLARE @TenDangNhap VARCHAR(50) = NULL;
DECLARE @Email NVARCHAR(150) = NULL;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.TaiKhoan a WITH (UPDLOCK, HOLDLOCK)
           JOIN dbo.VaiTro v ON v.MaVaiTro = a.MaVaiTro WHERE v.KyHieuVaiTro = 'ADMIN')
    THROW 50001, N'Hệ thống đã có quản trị viên.', 1;

UPDATE dbo.TaiKhoan
SET MaVaiTro = (SELECT MaVaiTro FROM dbo.VaiTro WHERE KyHieuVaiTro = 'ADMIN'),
    SecurityStamp = NEWID(), NgayCapNhat = SYSUTCDATETIME()
WHERE MaTaiKhoan = @MaTaiKhoan AND TenDangNhap = @TenDangNhap AND Email = @Email
    AND DangHoatDong = 1 AND DaXoa = 0
    AND MaVaiTro = (SELECT MaVaiTro FROM dbo.VaiTro WHERE KyHieuVaiTro = 'STUDENT');

IF @@ROWCOUNT <> 1
    THROW 50002, N'Kiểm tra lại tài khoản học viên cần cấp quyền quản trị.', 1;

UPDATE dbo.TokenDatLaiMatKhau SET NgaySuDung = SYSUTCDATETIME()
WHERE MaTaiKhoan = @MaTaiKhoan AND NgaySuDung IS NULL;

COMMIT TRANSACTION;
