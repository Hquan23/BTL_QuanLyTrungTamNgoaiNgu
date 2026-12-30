using Model;

namespace DAL;

public interface IAccountRepository
{
    Task<UserAccount?> TimTheoTenDangNhapAsync(string tenDangNhap, CancellationToken cancellationToken);
    Task<UserAccount?> TimTheoEmailAsync(string email, CancellationToken cancellationToken);
    Task<UserAccount?> TimTheoMaTaiKhoanAsync(long maTaiKhoan, CancellationToken cancellationToken);
    Task<UserAccount?> TaoTaiKhoanAsync(UserAccount account, CancellationToken cancellationToken);
    Task<TrangTaiKhoan> TimKiemAsync(TimTaiKhoanRequest request, CancellationToken cancellationToken);
    Task<IEnumerable<VaiTroDto>> LayVaiTroAsync(CancellationToken cancellationToken);
    Task<bool> CapNhatAsync(UserAccount account, CancellationToken cancellationToken);
    Task<bool> DoiTrangThaiAsync(long maTaiKhoan, bool dangHoatDong, CancellationToken cancellationToken);
    Task<bool> CapNhatMatKhauMaHoaAsync(long maTaiKhoan, string matKhauMaHoaCu, string matKhauMaHoa, CancellationToken cancellationToken);
    Task<bool> LuuTokenDatLaiMatKhauAsync(long maTaiKhoan, Guid securityStamp, string tokenHash, DateTimeOffset ngayHetHan, CancellationToken cancellationToken);
    Task<bool> DatLaiMatKhauAsync(string tokenHash, string matKhauMaHoa, DateTimeOffset now, CancellationToken cancellationToken);
    Task ThuHoiPhienDangNhapAsync(long maTaiKhoan, CancellationToken cancellationToken);
}
