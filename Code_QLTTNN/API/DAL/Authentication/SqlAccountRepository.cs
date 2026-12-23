using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Model.Authentication;

namespace DAL.Authentication;

public sealed class SqlAccountRepository(IConfiguration configuration) : IAccountRepository
{
    private const string SelectAccount = """
        SELECT a.MaTaiKhoan AS Id, a.TenDangNhap AS Username, a.Email,
               a.MatKhauMaHoa AS PasswordHash, v.KyHieuVaiTro AS Role,
               a.DangHoatDong AS IsActive, a.DaXoa AS IsDeleted, a.SecurityStamp,
               COALESCE(h.HoTen, g.HoTen, a.TenDangNhap) AS FullName
        FROM dbo.TaiKhoan a
        INNER JOIN dbo.VaiTro v ON v.MaVaiTro = a.MaVaiTro
        LEFT JOIN dbo.HocVien h ON h.MaTaiKhoan = a.MaTaiKhoan
        LEFT JOIN dbo.GiaoVien g ON g.MaTaiKhoan = a.MaTaiKhoan
        """;

    private SqlConnection CreateConnection() => new(
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối DefaultConnection."));

    private async Task<UserAccount?> FindAsync(string predicate, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserAccount>(
            new CommandDefinition(SelectAccount + predicate, parameters, cancellationToken: cancellationToken));
    }

    public Task<UserAccount?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.TenDangNhap = @username", new { username }, cancellationToken);

    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.Email = @email", new { email }, cancellationToken);

    public Task<UserAccount?> FindByIdAsync(long id, CancellationToken cancellationToken) =>
        FindAsync(" WHERE a.MaTaiKhoan = @id", new { id }, cancellationToken);

    public async Task<UserAccount?> CreateStudentAsync(UserAccount account, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            account.Id = await connection.QuerySingleAsync<long>(new CommandDefinition("""
                INSERT INTO dbo.TaiKhoan(MaVaiTro, TenDangNhap, MatKhauMaHoa, Email, SecurityStamp)
                OUTPUT INSERTED.MaTaiKhoan
                SELECT MaVaiTro, @Username, @PasswordHash, @Email, @SecurityStamp
                FROM dbo.VaiTro WHERE KyHieuVaiTro = 'STUDENT';
                """, account, transaction, cancellationToken: cancellationToken));

            // Tạo hồ sơ học viên trong cùng giao dịch với tài khoản.
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO dbo.HocVien(MaTaiKhoan, MaHocVien, HoTen, Email)
                VALUES (@Id, CONCAT('HV', @Id), @FullName, @Email);
                """, account, transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            return account;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }
    }

    public async Task<bool> UpdatePasswordHashAsync(long id, string previousHash, string passwordHash, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan SET MatKhauMaHoa = @passwordHash, NgayCapNhat = SYSUTCDATETIME()
            WHERE MaTaiKhoan = @id AND MatKhauMaHoa = @previousHash
              AND DangHoatDong = 1 AND DaXoa = 0;
            """, new { id, previousHash, passwordHash }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> SaveResetTokenAsync(long id, Guid securityStamp, string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO dbo.TokenDatLaiMatKhau(MaTaiKhoan, TokenHash, NgayHetHan)
            SELECT MaTaiKhoan, @tokenHash, @expiresAt
            FROM dbo.TaiKhoan
            WHERE MaTaiKhoan = @id AND SecurityStamp = @securityStamp
              AND DangHoatDong = 1 AND DaXoa = 0;
            """, new { id, securityStamp, tokenHash, expiresAt = expiresAt.UtcDateTime }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> ResetPasswordAsync(string tokenHash, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        // Khóa tài khoản trước để các yêu cầu đổi mật khẩu đồng thời được tuần tự hóa.
        var id = await connection.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT a.MaTaiKhoan
            FROM dbo.TaiKhoan a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.DangHoatDong = 1 AND a.DaXoa = 0
              AND EXISTS (SELECT 1 FROM dbo.TokenDatLaiMatKhau t
                          WHERE t.MaTaiKhoan = a.MaTaiKhoan AND t.TokenHash = @tokenHash
                            AND t.NgaySuDung IS NULL AND t.NgayHetHan > @now);
            """, new { tokenHash, now = now.UtcDateTime }, transaction, cancellationToken: cancellationToken));
        if (id is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan
            SET MatKhauMaHoa = @passwordHash, SecurityStamp = NEWID(), NgayCapNhat = @now
            WHERE MaTaiKhoan = @id;
            UPDATE dbo.TokenDatLaiMatKhau SET NgaySuDung = @now
            WHERE MaTaiKhoan = @id AND NgaySuDung IS NULL;
            """, new { id, passwordHash, now = now.UtcDateTime }, transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task RevokeSessionsAsync(long id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.TaiKhoan SET SecurityStamp = NEWID(), NgayCapNhat = SYSUTCDATETIME()
            WHERE MaTaiKhoan = @id;
            """, new { id }, cancellationToken: cancellationToken));
    }
}
