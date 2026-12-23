/* Chạy sau SQLBTL27.sql. Có thể chạy lại mà không mất dữ liệu. */
USE QLTrungTamNgoaiNgu;
GO

IF COL_LENGTH(N'dbo.TaiKhoan', N'SecurityStamp') IS NULL
BEGIN
    ALTER TABLE dbo.TaiKhoan ADD SecurityStamp UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_TaiKhoan_SecurityStamp DEFAULT NEWID() WITH VALUES;
END;
GO

IF OBJECT_ID(N'dbo.TokenDatLaiMatKhau', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TokenDatLaiMatKhau
    (
        MaToken BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaTaiKhoan BIGINT NOT NULL,
        TokenHash CHAR(64) NOT NULL,
        NgayTao DATETIME2(7) NOT NULL CONSTRAINT DF_ResetTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
        NgayHetHan DATETIME2(7) NOT NULL,
        NgaySuDung DATETIME2(7) NULL,
        CONSTRAINT FK_ResetTokens_Accounts FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        CONSTRAINT UQ_ResetTokens_Hash UNIQUE (TokenHash)
    );
    CREATE INDEX IX_ResetTokens_Account ON dbo.TokenDatLaiMatKhau(MaTaiKhoan, NgaySuDung);
END;
GO
