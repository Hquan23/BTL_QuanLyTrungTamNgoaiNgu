using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Model;

namespace DAL;

public sealed partial class SqlAccountRepository(IConfiguration configuration) : IAccountRepository
{
    private const string BangTaiKhoan = """
        FROM dbo.TaiKhoan a
        INNER JOIN dbo.VaiTro v ON v.MaVaiTro = a.MaVaiTro
        LEFT JOIN dbo.HocVien h ON h.MaTaiKhoan = a.MaTaiKhoan AND v.KyHieuVaiTro = 'STUDENT' AND h.DaXoa = 0
        LEFT JOIN dbo.GiaoVien g ON g.MaTaiKhoan = a.MaTaiKhoan AND v.KyHieuVaiTro = 'TEACHER' AND g.DaXoa = 0
        """;

    private const string SelectAccount = """
        SELECT a.MaTaiKhoan, a.TenDangNhap, a.Email, a.MatKhauMaHoa,
               v.KyHieuVaiTro, a.DangHoatDong, a.DaXoa, a.SecurityStamp,
               COALESCE(h.HoTen, g.HoTen, a.TenDangNhap) AS HoTen
        """ + " " + BangTaiKhoan;

    private SqlConnection CreateConnection() => new(
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối DefaultConnection."));

    private async Task<UserAccount?> FindAsync(string predicate, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserAccount>(
            new CommandDefinition(SelectAccount + predicate, parameters, cancellationToken: cancellationToken));
    }

    public Task<UserAccount?> TimTheoTenDangNhapAsync(string tenDangNhap, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.TenDangNhap = @tenDangNhap", new { tenDangNhap }, cancellationToken);

    public Task<UserAccount?> TimTheoEmailAsync(string email, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.Email = @email", new { email }, cancellationToken);

    public Task<UserAccount?> TimTheoMaTaiKhoanAsync(long maTaiKhoan, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.MaTaiKhoan = @maTaiKhoan", new { maTaiKhoan }, cancellationToken);

    public async Task<UserAccount?> TaoTaiKhoanAsync(UserAccount account, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var maTaiKhoan = await connection.QuerySingleAsync<long>(new CommandDefinition("""
                INSERT INTO dbo.TaiKhoan(MaVaiTro, TenDangNhap, MatKhauMaHoa, Email, SecurityStamp)
                OUTPUT INSERTED.MaTaiKhoan
                SELECT MaVaiTro, @TenDangNhap, @MatKhauMaHoa, @Email, @SecurityStamp
                FROM dbo.VaiTro WHERE KyHieuVaiTro = @KyHieuVaiTro;
                """, account, transaction, cancellationToken: cancellationToken));

            account = account with { MaTaiKhoan = maTaiKhoan };
            await connection.ExecuteAsync(new CommandDefinition(DongBoHoSo, account, transaction,
                cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            return account;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }
    }

    public async Task<bool> CapNhatMatKhauMaHoaAsync(long maTaiKhoan, string matKhauMaHoaCu, string matKhauMaHoa, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan SET MatKhauMaHoa = @matKhauMaHoa, NgayCapNhat = SYSUTCDATETIME()
            WHERE MaTaiKhoan = @maTaiKhoan AND MatKhauMaHoa = @matKhauMaHoaCu
              AND DangHoatDong = 1 AND DaXoa = 0;
            """, new { maTaiKhoan, matKhauMaHoaCu, matKhauMaHoa }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> LuuTokenDatLaiMatKhauAsync(long maTaiKhoan, Guid securityStamp, string tokenHash, DateTimeOffset ngayHetHan, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO dbo.TokenDatLaiMatKhau(MaTaiKhoan, TokenHash, NgayHetHan)
            SELECT MaTaiKhoan, @tokenHash, @ngayHetHan
            FROM dbo.TaiKhoan
            WHERE MaTaiKhoan = @maTaiKhoan AND SecurityStamp = @securityStamp
              AND DangHoatDong = 1 AND DaXoa = 0;
            """, new { maTaiKhoan, securityStamp, tokenHash, ngayHetHan = ngayHetHan.UtcDateTime }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> DatLaiMatKhauAsync(string tokenHash, string matKhauMaHoa, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        // Khóa tài khoản trước để các yêu cầu đổi mật khẩu đồng thời được tuần tự hóa.
        var maTaiKhoan = await connection.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT a.MaTaiKhoan
            FROM dbo.TaiKhoan a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.DangHoatDong = 1 AND a.DaXoa = 0
              AND EXISTS (SELECT 1 FROM dbo.TokenDatLaiMatKhau t
                          WHERE t.MaTaiKhoan = a.MaTaiKhoan AND t.TokenHash = @tokenHash
                            AND t.NgaySuDung IS NULL AND t.NgayHetHan > @now);
            """, new { tokenHash, now = now.UtcDateTime }, transaction, cancellationToken: cancellationToken));
        if (maTaiKhoan is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan
            SET MatKhauMaHoa = @matKhauMaHoa, SecurityStamp = NEWID(), NgayCapNhat = @now
            WHERE MaTaiKhoan = @maTaiKhoan;
            UPDATE dbo.TokenDatLaiMatKhau SET NgaySuDung = @now
            WHERE MaTaiKhoan = @maTaiKhoan AND NgaySuDung IS NULL;
            """, new { maTaiKhoan, matKhauMaHoa, now = now.UtcDateTime }, transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task ThuHoiPhienDangNhapAsync(long maTaiKhoan, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan SET SecurityStamp = NEWID(), NgayCapNhat = SYSUTCDATETIME()
            WHERE MaTaiKhoan = @maTaiKhoan;
            """, new { maTaiKhoan }, cancellationToken: cancellationToken));
    }
}
