using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

public sealed partial class SqlAccountRepository
{
    // Giữ mã hồ sơ cũ để không làm mất liên kết ghi danh, điểm và phân công khi đổi vai trò.
    private const string DongBoHoSo = """
        IF @KyHieuVaiTro = 'STUDENT'
        BEGIN
            UPDATE dbo.HocVien SET HoTen = @HoTen, Email = @Email WHERE MaTaiKhoan = @MaTaiKhoan;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.HocVien(MaTaiKhoan, MaHocVien, HoTen, Email)
                VALUES (@MaTaiKhoan, CONCAT('HV', @MaTaiKhoan), @HoTen, @Email);
        END
        ELSE IF @KyHieuVaiTro = 'TEACHER'
        BEGIN
            UPDATE dbo.GiaoVien SET HoTen = @HoTen, Email = @Email WHERE MaTaiKhoan = @MaTaiKhoan;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.GiaoVien(MaTaiKhoan, MaGiaoVien, HoTen, Email)
                VALUES (@MaTaiKhoan, CONCAT('GV', @MaTaiKhoan), @HoTen, @Email);
        END
        """;

    private const string ThuHoiLienKet = """
        UPDATE dbo.TokenDatLaiMatKhau SET NgaySuDung = SYSUTCDATETIME()
        WHERE MaTaiKhoan = @MaTaiKhoan AND NgaySuDung IS NULL;
        """;

    public async Task<IEnumerable<VaiTroDto>> LayVaiTroAsync(CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QueryAsync<VaiTroDto>(new CommandDefinition("""
            SELECT MaVaiTro, KyHieuVaiTro, TenVaiTro FROM dbo.VaiTro
            WHERE KyHieuVaiTro IN ('ADMIN', 'TEACHER', 'STUDENT') ORDER BY MaVaiTro;
            """, cancellationToken: cancellationToken));
    }

    public async Task<TrangTaiKhoan> TimKiemAsync(TimTaiKhoanRequest request, CancellationToken cancellationToken)
    {
        const string loc = BangTaiKhoan + " " + """
            WHERE a.DaXoa = 0 AND (@TuKhoa = '' OR CHARINDEX(@TuKhoa, a.TenDangNhap) > 0
                OR CHARINDEX(@TuKhoa, a.Email) > 0 OR CHARINDEX(@TuKhoa, COALESCE(h.HoTen, g.HoTen)) > 0)
            """;
        const string sql = $"""
            SELECT COUNT_BIG(*) {loc};
            SELECT a.MaTaiKhoan, a.TenDangNhap, a.Email, COALESCE(h.HoTen, g.HoTen, a.TenDangNhap) AS HoTen,
                   v.KyHieuVaiTro, a.DangHoatDong
            {loc} ORDER BY a.MaTaiKhoan OFFSET @BoQua ROWS FETCH NEXT @KichThuocTrang ROWS ONLY;
            """;
        await using var connection = CreateConnection();
        using var result = await connection.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            TuKhoa = request.TuKhoa?.Trim() ?? "",
            BoQua = (long)(request.Trang - 1) * request.KichThuocTrang,
            request.KichThuocTrang
        }, cancellationToken: cancellationToken));
        return new TrangTaiKhoan(request.Trang, request.KichThuocTrang,
            await result.ReadSingleAsync<long>(), await result.ReadAsync<TaiKhoanDto>());
    }

    public async Task<bool> CapNhatAsync(UserAccount account, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var changed = await connection.ExecuteAsync(new CommandDefinition("""
                UPDATE dbo.TaiKhoan SET TenDangNhap = @TenDangNhap, Email = @Email,
                    MaVaiTro = (SELECT MaVaiTro FROM dbo.VaiTro WHERE KyHieuVaiTro = @KyHieuVaiTro),
                    SecurityStamp = NEWID(), NgayCapNhat = SYSUTCDATETIME()
                WHERE MaTaiKhoan = @MaTaiKhoan AND DaXoa = 0 AND SecurityStamp = @SecurityStamp;
                """, account, transaction, cancellationToken: cancellationToken));
            if (changed != 1) return false;
            await connection.ExecuteAsync(new CommandDefinition(DongBoHoSo + " " + ThuHoiLienKet,
                account, transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }

    public async Task<bool> DoiTrangThaiAsync(long maTaiKhoan, bool dangHoatDong, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var changed = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan SET DangHoatDong = @DangHoatDong, SecurityStamp = NEWID(),
                NgayCapNhat = SYSUTCDATETIME() WHERE MaTaiKhoan = @MaTaiKhoan AND DaXoa = 0;
            """, new { MaTaiKhoan = maTaiKhoan, DangHoatDong = dangHoatDong }, transaction,
            cancellationToken: cancellationToken));
        if (changed != 1) return false;
        await connection.ExecuteAsync(new CommandDefinition(ThuHoiLienKet, new { MaTaiKhoan = maTaiKhoan },
            transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
