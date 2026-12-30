/*
    CSDL: BT27_QuanLyTrungTamNgoaiNgu
    Đề tài : Bài tập lớn 27 - Quản lý trung tâm ngoại ngữ
    Hệ QTCSDL: Microsoft SQL Server
    Phiên bản: SQL Server 2019+
    Ghi chú   : Tập lệnh khởi tạo cấu trúc và dữ liệu vai trò ban đầu.
              Mật khẩu và tài khoản mẫu không được tạo trong tập lệnh này.
*/

IF DB_ID(N'QLTrungTamNgoaiNgu') IS NULL
BEGIN
    CREATE DATABASE QLTrungTamNgoaiNgu;
END
GO

USE QLTrungTamNgoaiNgu;
GO

/* =========================================================
   1. TÀI KHOẢN VÀ PHÂN QUYỀN
   ========================================================= */

CREATE TABLE dbo.VaiTro
(
    MaVaiTro       INT IDENTITY(1,1) PRIMARY KEY,
    KyHieuVaiTro VARCHAR(30) NOT NULL UNIQUE,
    TenVaiTro     NVARCHAR(100) NOT NULL,
    MoTa  NVARCHAR(255) NULL
);
GO

CREATE TABLE dbo.TaiKhoan
(
    MaTaiKhoan          BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaVaiTro          INT NOT NULL,
    TenDangNhap        VARCHAR(50) NOT NULL,
    MatKhauMaHoa    NVARCHAR(255) NOT NULL,
    Email           NVARCHAR(150) NOT NULL,
    DangHoatDong        BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    DaXoa       BIT NOT NULL CONSTRAINT DF_Users_IsDeleted DEFAULT 0,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
    NgayCapNhat       DATETIME2(0) NULL,
    CONSTRAINT UQ_Users_Username UNIQUE (TenDangNhap),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (MaVaiTro) REFERENCES dbo.VaiTro(MaVaiTro)
);
GO

/* =========================================================
   2. HỒ SƠ GIÁO VIÊN, HỌC VIÊN
   ========================================================= */

CREATE TABLE dbo.GiaoVien
(
    MaGV       BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaTaiKhoan          BIGINT NULL,
    MaGiaoVien    VARCHAR(20) NOT NULL,
    HoTen        NVARCHAR(150) NOT NULL,
    NgaySinh     DATE NULL,
    GioiTinh          NVARCHAR(10) NULL,
    SoDienThoai           VARCHAR(20) NULL,
    Email           NVARCHAR(150) NULL,
    ChuyenMon  NVARCHAR(150) NULL,
    NgayVaoLam        DATE NULL,
    DangHoatDong        BIT NOT NULL CONSTRAINT DF_Teachers_IsActive DEFAULT 1,
    DaXoa       BIT NOT NULL CONSTRAINT DF_Teachers_IsDeleted DEFAULT 0,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Teachers_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Teachers_TeacherCode UNIQUE (MaGiaoVien),
    CONSTRAINT FK_Teachers_Users FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan)
);
GO
CREATE UNIQUE INDEX UX_Teachers_UserId
ON dbo.GiaoVien(MaTaiKhoan) WHERE MaTaiKhoan IS NOT NULL;
GO

CREATE TABLE dbo.HocVien
(
    MaHV       BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaTaiKhoan          BIGINT NULL,
    MaHocVien     VARCHAR(20) NOT NULL,
    HoTen        NVARCHAR(150) NOT NULL,
    NgaySinh     DATE NULL,
    GioiTinh          NVARCHAR(10) NULL,
    SoDienThoai           VARCHAR(20) NULL,
    Email           NVARCHAR(150) NULL,
    DiaChi         NVARCHAR(300) NULL,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Students_CreatedAt DEFAULT SYSDATETIME(),
    DangHoatDong        BIT NOT NULL CONSTRAINT DF_Students_IsActive DEFAULT 1,
    DaXoa       BIT NOT NULL CONSTRAINT DF_Students_IsDeleted DEFAULT 0,
    CONSTRAINT UQ_Students_StudentCode UNIQUE (MaHocVien),
    CONSTRAINT FK_Students_Users FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan)
);
GO
CREATE UNIQUE INDEX UX_Students_UserId
ON dbo.HocVien(MaTaiKhoan) WHERE MaTaiKhoan IS NOT NULL;
GO

/* =========================================================
   3. KHÓA HỌC, LỚP HỌC, PHÒNG VÀ LỊCH HỌC
   ========================================================= */

CREATE TABLE dbo.KhoaHoc
(
    MaKhoaHoc        BIGINT IDENTITY(1,1) PRIMARY KEY,
    KyHieuKhoaHoc VARCHAR(20) NOT NULL,
    TenKhoaHoc      NVARCHAR(150) NOT NULL,
    MoTa     NVARCHAR(1000) NULL,
    TrinhDo       NVARCHAR(50) NULL,
    ThoiLuongGio   INT NOT NULL,
    HocPhi      DECIMAL(18,2) NOT NULL,
    DangHoatDong        BIT NOT NULL CONSTRAINT DF_Courses_IsActive DEFAULT 1,
    DaXoa       BIT NOT NULL CONSTRAINT DF_Courses_IsDeleted DEFAULT 0,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_KhoaHoc_KyHieu UNIQUE (KyHieuKhoaHoc),
    CONSTRAINT CK_Courses_DurationHours CHECK (ThoiLuongGio > 0),
    CONSTRAINT CK_Courses_TuitionFee CHECK (HocPhi >= 0)
);
GO

CREATE TABLE dbo.LopHoc
(
    MaLop         BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaKhoaHoc        BIGINT NOT NULL,
    MaLopHoc       VARCHAR(20) NOT NULL,
    TenLopHoc       NVARCHAR(150) NOT NULL,
    SiSoToiDa     INT NOT NULL,
    NgayBatDau       DATE NOT NULL,
    NgayKetThuc         DATE NOT NULL,
    TrangThai          NVARCHAR(30) NOT NULL CONSTRAINT DF_Classes_Status DEFAULT N'Chưa khai giảng',
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Classes_CreatedAt DEFAULT SYSDATETIME(),
    DaXoa       BIT NOT NULL CONSTRAINT DF_Classes_IsDeleted DEFAULT 0,
    CONSTRAINT UQ_Classes_ClassCode UNIQUE (MaLopHoc),
    CONSTRAINT FK_Classes_Courses FOREIGN KEY (MaKhoaHoc) REFERENCES dbo.KhoaHoc(MaKhoaHoc),
    CONSTRAINT CK_Classes_MaxStudents CHECK (SiSoToiDa > 0),
    CONSTRAINT CK_Classes_Dates CHECK (NgayKetThuc >= NgayBatDau),
    CONSTRAINT CK_Classes_Status CHECK (TrangThai IN (N'Chưa khai giảng', N'Đang học', N'Đã kết thúc', N'Đã hủy'))
);
GO

CREATE TABLE dbo.PhanCongGiaoVien
(
    MaPhanCong    BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaGV       BIGINT NOT NULL,
    MaLop         BIGINT NOT NULL,
    NgayPhanCong      DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherAssignments_AssignedAt DEFAULT SYSDATETIME(),
    LaGiaoVienChinh   BIT NOT NULL CONSTRAINT DF_TeacherAssignments_IsMain DEFAULT 0,
    CONSTRAINT FK_TeacherAssignments_Teachers FOREIGN KEY (MaGV) REFERENCES dbo.GiaoVien(MaGV),
    CONSTRAINT FK_TeacherAssignments_Classes FOREIGN KEY (MaLop) REFERENCES dbo.LopHoc(MaLop),
    CONSTRAINT UQ_TeacherAssignments UNIQUE (MaGV, MaLop)
);
GO

CREATE TABLE dbo.PhongHoc
(
    MaPhong          INT IDENTITY(1,1) PRIMARY KEY,
    MaPhongHoc        VARCHAR(20) NOT NULL UNIQUE,
    TenPhongHoc        NVARCHAR(100) NOT NULL,
    SucChua        INT NOT NULL,
    DangHoatDong        BIT NOT NULL CONSTRAINT DF_Rooms_IsActive DEFAULT 1,
    CONSTRAINT CK_Rooms_Capacity CHECK (SucChua > 0)
);
GO

CREATE TABLE dbo.LichHoc
(
    MaLichHoc      BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaLop         BIGINT NOT NULL,
    MaPhong          INT NULL,
    NgayHoc       DATE NOT NULL,
    GioBatDau       TIME(0) NOT NULL,
    GioKetThuc         TIME(0) NOT NULL,
    NoiDungBuoiHoc   NVARCHAR(500) NULL,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Schedules_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Schedules_Classes FOREIGN KEY (MaLop) REFERENCES dbo.LopHoc(MaLop),
    CONSTRAINT FK_Schedules_Rooms FOREIGN KEY (MaPhong) REFERENCES dbo.PhongHoc(MaPhong),
    CONSTRAINT CK_Schedules_Time CHECK (GioKetThuc > GioBatDau)
);
GO
CREATE INDEX IX_Schedules_Class_Date ON dbo.LichHoc(MaLop, NgayHoc);
GO

/* =========================================================
   4. ĐĂNG KÝ KHÓA HỌC VÀ GHI DANH LỚP
   ========================================================= */

CREATE TABLE dbo.DangKyKhoaHoc
(
    MaDangKy  BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaHV       BIGINT NOT NULL,
    MaKhoaHoc        BIGINT NOT NULL,
    NgayDangKy    DATETIME2(0) NOT NULL CONSTRAINT DF_CourseRegistrations_RegisteredAt DEFAULT SYSDATETIME(),
    TrangThai          NVARCHAR(30) NOT NULL CONSTRAINT DF_CourseRegistrations_Status DEFAULT N'Chờ duyệt',
    GhiChu            NVARCHAR(500) NULL,
    CONSTRAINT FK_CourseRegistrations_Students FOREIGN KEY (MaHV) REFERENCES dbo.HocVien(MaHV),
    CONSTRAINT FK_CourseRegistrations_Courses FOREIGN KEY (MaKhoaHoc) REFERENCES dbo.KhoaHoc(MaKhoaHoc),
    CONSTRAINT CK_CourseRegistrations_Status CHECK (TrangThai IN (N'Chờ duyệt', N'Đã duyệt', N'Từ chối', N'Đã hủy'))
);
GO
CREATE INDEX IX_CourseRegistrations_Student_Status
ON dbo.DangKyKhoaHoc(MaHV, TrangThai);
GO

CREATE TABLE dbo.GhiDanh
(
    MaGhiDanh    BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaDangKy  BIGINT NULL,
    MaHV       BIGINT NOT NULL,
    MaLop         BIGINT NOT NULL,
    NgayGhiDanh      DATETIME2(0) NOT NULL CONSTRAINT DF_Enrollments_EnrolledAt DEFAULT SYSDATETIME(),
    HocPhiTaiThoiDiemGhiDanh DECIMAL(18,2) NOT NULL,
    TrangThai          NVARCHAR(30) NOT NULL CONSTRAINT DF_Enrollments_Status DEFAULT N'Đang học',
    CONSTRAINT FK_Enrollments_Registrations FOREIGN KEY (MaDangKy) REFERENCES dbo.DangKyKhoaHoc(MaDangKy),
    CONSTRAINT FK_Enrollments_Students FOREIGN KEY (MaHV) REFERENCES dbo.HocVien(MaHV),
    CONSTRAINT FK_Enrollments_Classes FOREIGN KEY (MaLop) REFERENCES dbo.LopHoc(MaLop),
    CONSTRAINT CK_Enrollments_Tuition CHECK (HocPhiTaiThoiDiemGhiDanh >= 0),
    CONSTRAINT CK_Enrollments_Status CHECK (TrangThai IN (N'Đang học', N'Hoàn thành', N'Bảo lưu', N'Đã thôi học'))
);
GO
CREATE UNIQUE INDEX UX_Enrollments_Student_Class
ON dbo.GhiDanh(MaHV, MaLop);
GO
CREATE INDEX IX_Enrollments_Class_Status
ON dbo.GhiDanh(MaLop, TrangThai);
GO

/* =========================================================
   5. KỲ THI VÀ KẾT QUẢ
   ========================================================= */

CREATE TABLE dbo.KyThi
(
    MaKyThi          BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaKhoaHoc        BIGINT NOT NULL,
    MaLop         BIGINT NULL,
    TenKyThi        NVARCHAR(150) NOT NULL,
    LoaiKyThi        NVARCHAR(30) NOT NULL,
    ThoiGianThi        DATETIME2(0) NOT NULL,
    DiemToiDa        DECIMAL(5,2) NOT NULL CONSTRAINT DF_Exams_MaxScore DEFAULT 10,
    MoTa     NVARCHAR(500) NULL,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_Exams_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Exams_Courses FOREIGN KEY (MaKhoaHoc) REFERENCES dbo.KhoaHoc(MaKhoaHoc),
    CONSTRAINT FK_Exams_Classes FOREIGN KEY (MaLop) REFERENCES dbo.LopHoc(MaLop),
    CONSTRAINT CK_Exams_Type CHECK (LoaiKyThi IN (N'Thi xếp lớp', N'Kiểm tra định kỳ', N'Thi cuối khóa')),
    CONSTRAINT CK_Exams_MaxScore CHECK (DiemToiDa > 0)
);
GO

CREATE TABLE dbo.KetQuaThi
(
    MaKetQua         BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaKyThi          BIGINT NOT NULL,
    MaHV       BIGINT NOT NULL,
    DiemSo           DECIMAL(5,2) NOT NULL,
    NhanXet        NVARCHAR(500) NULL,
    NguoiNhapDiem        BIGINT NULL,
    NgayNhapDiem        DATETIME2(0) NOT NULL CONSTRAINT DF_Grades_GradedAt DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Grades_Exams FOREIGN KEY (MaKyThi) REFERENCES dbo.KyThi(MaKyThi),
    CONSTRAINT FK_Grades_Students FOREIGN KEY (MaHV) REFERENCES dbo.HocVien(MaHV),
    CONSTRAINT FK_Grades_Users FOREIGN KEY (NguoiNhapDiem) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
    CONSTRAINT UQ_Grades_Exam_Student UNIQUE (MaKyThi, MaHV),
    CONSTRAINT CK_Grades_Score CHECK (DiemSo >= 0)
);
GO

/* =========================================================
   6. HỌC PHÍ, HÓA ĐƠN VÀ THANH TOÁN
   ========================================================= */

CREATE TABLE dbo.HoaDon
(
    MaHoaDon       BIGINT IDENTITY(1,1) PRIMARY KEY,
    SoHoaDon       VARCHAR(30) NOT NULL UNIQUE,
    MaHV       BIGINT NOT NULL,
    MaGhiDanh    BIGINT NULL,
    NgayLap        DATETIME2(0) NOT NULL CONSTRAINT DF_Invoices_IssuedAt DEFAULT SYSDATETIME(),
    HanThanhToan         DATE NULL,
    TongTien     DECIMAL(18,2) NOT NULL,
    TrangThai          NVARCHAR(30) NOT NULL CONSTRAINT DF_Invoices_Status DEFAULT N'Chưa thanh toán',
    GhiChu            NVARCHAR(500) NULL,
    NguoiLap       BIGINT NULL,
    CONSTRAINT FK_Invoices_Students FOREIGN KEY (MaHV) REFERENCES dbo.HocVien(MaHV),
    CONSTRAINT FK_Invoices_Enrollments FOREIGN KEY (MaGhiDanh) REFERENCES dbo.GhiDanh(MaGhiDanh),
    CONSTRAINT FK_Invoices_Users FOREIGN KEY (NguoiLap) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
    CONSTRAINT CK_Invoices_TotalAmount CHECK (TongTien >= 0),
    CONSTRAINT CK_Invoices_Status CHECK (TrangThai IN (N'Chưa thanh toán', N'Thanh toán một phần', N'Đã thanh toán', N'Đã hủy'))
);
GO
CREATE INDEX IX_Invoices_Student_Status ON dbo.HoaDon(MaHV, TrangThai);
GO

CREATE TABLE dbo.ThanhToan
(
    MaThanhToan       BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaHoaDon       BIGINT NOT NULL,
    NgayThanhToan          DATETIME2(0) NOT NULL CONSTRAINT DF_Payments_PaidAt DEFAULT SYSDATETIME(),
    SoTien          DECIMAL(18,2) NOT NULL,
    PhuongThucThanhToan   NVARCHAR(30) NOT NULL,
    MaThamChieu     VARCHAR(100) NULL,
    NguoiThu      BIGINT NULL,
    GhiChu            NVARCHAR(500) NULL,
    CONSTRAINT FK_Payments_Invoices FOREIGN KEY (MaHoaDon) REFERENCES dbo.HoaDon(MaHoaDon),
    CONSTRAINT FK_Payments_Users FOREIGN KEY (NguoiThu) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
    CONSTRAINT CK_Payments_Amount CHECK (SoTien > 0),
    CONSTRAINT CK_Payments_Method CHECK (PhuongThucThanhToan IN (N'Tiền mặt', N'Chuyển khoản', N'Khác'))
);
GO
CREATE INDEX IX_Payments_Invoice_PaidAt ON dbo.ThanhToan(MaHoaDon, NgayThanhToan);
GO

/* =========================================================
   7. CHỨNG CHỈ HOÀN THÀNH
   ========================================================= */

CREATE TABLE dbo.ChungChi
(
    MaChungChi   BIGINT IDENTITY(1,1) PRIMARY KEY,
    SoChungChi   VARCHAR(40) NOT NULL UNIQUE,
    MaHV       BIGINT NOT NULL,
    MaKhoaHoc        BIGINT NOT NULL,
    NgayLap        DATE NOT NULL CONSTRAINT DF_Certificates_IssuedAt DEFAULT CONVERT(date, GETDATE()),
    TrangThai          NVARCHAR(20) NOT NULL CONSTRAINT DF_Certificates_Status DEFAULT N'Có hiệu lực',
    DuongDanPDF         NVARCHAR(500) NULL,
    NguoiCap        BIGINT NULL,
    CONSTRAINT FK_Certificates_Students FOREIGN KEY (MaHV) REFERENCES dbo.HocVien(MaHV),
    CONSTRAINT FK_Certificates_Courses FOREIGN KEY (MaKhoaHoc) REFERENCES dbo.KhoaHoc(MaKhoaHoc),
    CONSTRAINT FK_Certificates_Users FOREIGN KEY (NguoiCap) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
    CONSTRAINT UQ_Certificates_Student_Course UNIQUE (MaHV, MaKhoaHoc),
    CONSTRAINT CK_Certificates_Status CHECK (TrangThai IN (N'Có hiệu lực', N'Đã thu hồi'))
);
GO

/* =========================================================
   8. NHẬT KÝ HỆ THỐNG
   ========================================================= */

CREATE TABLE dbo.NhatKyHeThong
(
    MaNhatKy      BIGINT IDENTITY(1,1) PRIMARY KEY,
    MaTaiKhoan          BIGINT NULL,
    HanhDong          NVARCHAR(100) NOT NULL,
    TenDoiTuong      NVARCHAR(100) NOT NULL,
    MaDoiTuong        NVARCHAR(100) NULL,
    DuLieuCu         NVARCHAR(MAX) NULL,
    DuLieuMoi         NVARCHAR(MAX) NULL,
    DiaChiIP       VARCHAR(45) NULL,
    NgayTao       DATETIME2(0) NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan)
);
GO
CREATE INDEX IX_AuditLogs_Entity ON dbo.NhatKyHeThong(TenDoiTuong, MaDoiTuong, NgayTao);
GO

/* =========================================================
   9. DỮ LIỆU DANH MỤC BAN ĐẦU
   ========================================================= */

INSERT INTO dbo.VaiTro(KyHieuVaiTro, TenVaiTro, MoTa)
VALUES
('ADMIN', N'Admin', N'Quản trị toàn bộ hệ thống'),
('TEACHER', N'Giáo viên', N'Quản lý lớp được phân công và kết quả học tập'),
('STUDENT', N'Học viên', N'Đăng ký khóa học và xem thông tin học tập cá nhân');
GO

/* =========================================================
   10. KHUNG NHÌN PHỤC VỤ BÁO CÁO CƠ BẢN
   ========================================================= */

CREATE VIEW dbo.vw_SiSoLopHoc
AS
SELECT
    c.MaLop,
    c.MaLopHoc,
    c.TenLopHoc,
    co.KyHieuKhoaHoc,
    co.TenKhoaHoc,
    c.SiSoToiDa,
    COUNT(e.MaGhiDanh) AS SoHocVienGhiDanh
FROM dbo.LopHoc c
INNER JOIN dbo.KhoaHoc co ON co.MaKhoaHoc = c.MaKhoaHoc
LEFT JOIN dbo.GhiDanh e
    ON e.MaLop = c.MaLop
   AND e.TrangThai IN (N'Đang học', N'Hoàn thành')
WHERE c.DaXoa = 0
GROUP BY c.MaLop, c.MaLopHoc, c.TenLopHoc, co.KyHieuKhoaHoc,
         co.TenKhoaHoc, c.SiSoToiDa;
GO

CREATE VIEW dbo.vw_KetQuaThiHocVien
AS
SELECT
    s.MaHV,
    s.MaHocVien,
    s.HoTen,
    ex.MaKyThi,
    ex.TenKyThi,
    ex.LoaiKyThi,
    ex.ThoiGianThi,
    g.DiemSo,
    ex.DiemToiDa,
    g.NgayNhapDiem
FROM dbo.KetQuaThi g
INNER JOIN dbo.HocVien s ON s.MaHV = g.MaHV
INNER JOIN dbo.KyThi ex ON ex.MaKyThi = g.MaKyThi
WHERE s.DaXoa = 0;
GO
