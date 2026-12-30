using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Model;

namespace DAL;

public sealed class PhamViLopHocRepository(IConfiguration configuration)
{
    private SqlConnection CreateConnection() => new(configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối DefaultConnection."));

    private const string PhamVi = """
        FROM dbo.LopHoc l
        WHERE l.DaXoa = 0 AND (
            @KyHieuVaiTro = 'ADMIN'
            OR (@KyHieuVaiTro = 'TEACHER' AND EXISTS (
                SELECT 1 FROM dbo.PhanCongGiaoVien p JOIN dbo.GiaoVien g ON g.MaGV = p.MaGV
                WHERE p.MaLop = l.MaLop AND g.MaTaiKhoan = @MaTaiKhoan AND g.DangHoatDong = 1 AND g.DaXoa = 0))
            OR (@KyHieuVaiTro = 'STUDENT' AND EXISTS (
                SELECT 1 FROM dbo.GhiDanh d JOIN dbo.HocVien h ON h.MaHV = d.MaHV
                WHERE d.MaLop = l.MaLop AND h.MaTaiKhoan = @MaTaiKhoan AND h.DangHoatDong = 1 AND h.DaXoa = 0
                    AND d.TrangThai IN (N'Đang học', N'Hoàn thành')))
        )
        """;

    public async Task<IEnumerable<LopHocDto>> LayLopAsync(long maTaiKhoan, string kyHieuVaiTro, CancellationToken ct)
    {
        await using var connection = CreateConnection();
        return await connection.QueryAsync<LopHocDto>(new CommandDefinition($"""
            SELECT l.MaLop, l.MaLopHoc, l.TenLopHoc, l.TrangThai
            {PhamVi} ORDER BY l.MaLop;
            """, new { MaTaiKhoan = maTaiKhoan, KyHieuVaiTro = kyHieuVaiTro }, cancellationToken: ct));
    }

    public async Task<IEnumerable<HocVienTrongLop>?> LayHocVienAsync(long maTaiKhoan, string kyHieuVaiTro,
        long maLop, CancellationToken ct)
    {
        await using var connection = CreateConnection();
        using var result = await connection.QueryMultipleAsync(new CommandDefinition($"""
            IF NOT EXISTS (SELECT 1 {PhamVi} AND l.MaLop = @MaLop AND @KyHieuVaiTro IN ('ADMIN', 'TEACHER'))
            BEGIN
                SELECT 0;
                RETURN;
            END;
            SELECT 1;
            SELECT h.MaHV, h.MaHocVien, h.HoTen FROM dbo.HocVien h
            JOIN dbo.GhiDanh d ON d.MaHV = h.MaHV
            WHERE d.MaLop = @MaLop AND h.DaXoa = 0 AND d.TrangThai IN (N'Đang học', N'Hoàn thành')
            ORDER BY h.HoTen, h.MaHV;
            """, new { MaTaiKhoan = maTaiKhoan, KyHieuVaiTro = kyHieuVaiTro, MaLop = maLop }, cancellationToken: ct));
        if (await result.ReadSingleAsync<int>() == 0) return null;
        return await result.ReadAsync<HocVienTrongLop>();
    }
}
