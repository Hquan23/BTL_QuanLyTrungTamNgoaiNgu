using DAL;
using Microsoft.AspNetCore.Identity;
using Model;

namespace BLL;

public sealed class QuanLyTaiKhoanService(IAccountRepository accounts, IPasswordHasher<UserAccount> hasher)
{
    public Task<TrangTaiKhoan> TimKiemAsync(TimTaiKhoanRequest request, CancellationToken ct) =>
        accounts.TimKiemAsync(request, ct);

    public Task<IEnumerable<VaiTroDto>> LayVaiTroAsync(CancellationToken ct) => accounts.LayVaiTroAsync(ct);

    public async Task<TaiKhoanDto> TaoAsync(TaoTaiKhoanRequest request, CancellationToken ct)
    {
        var account = GanThongTin(new UserAccount(), request);
        account = account with { MatKhauMaHoa = hasher.HashPassword(account, request.MatKhau) };
        var created = await accounts.TaoTaiKhoanAsync(account, ct)
            ?? throw new AuthException(409, "Tên đăng nhập hoặc email đã được sử dụng.");
        return ThongTin(created);
    }

    public async Task<TaiKhoanDto> CapNhatAsync(long nguoiSua, long maTaiKhoan, CapNhatTaiKhoanRequest request, CancellationToken ct)
    {
        if (nguoiSua == maTaiKhoan && request.KyHieuVaiTro != RoleNames.Admin)
            throw new AuthException(409, "Bạn không thể tự bỏ quyền quản trị của mình.");
        var account = await accounts.TimTheoMaTaiKhoanAsync(maTaiKhoan, ct);
        if (account is null || account.DaXoa) throw new AuthException(404, "Không tìm thấy tài khoản.");
        account = GanThongTin(account, request);
        if (!await accounts.CapNhatAsync(account, ct))
            throw new AuthException(409, "Tên đăng nhập, email bị trùng hoặc tài khoản vừa thay đổi.");
        return ThongTin(account);
    }

    public async Task DoiTrangThaiAsync(long nguoiSua, long maTaiKhoan, bool dangHoatDong, CancellationToken ct)
    {
        if (nguoiSua == maTaiKhoan && !dangHoatDong)
            throw new AuthException(409, "Bạn không thể tự khóa tài khoản của mình.");
        if (!await accounts.DoiTrangThaiAsync(maTaiKhoan, dangHoatDong, ct))
            throw new AuthException(404, "Không tìm thấy tài khoản.");
    }

    private static UserAccount GanThongTin(UserAccount account, CapNhatTaiKhoanRequest request)
    {
        var tenDangNhap = request.TenDangNhap.Trim().ToLowerInvariant();
        var hoTen = account.HoTen;
        // SQL chỉ lưu họ tên trong hồ sơ giáo viên và học viên.
        if (request.KyHieuVaiTro == RoleNames.Admin)
            hoTen = tenDangNhap;
        else if (!string.IsNullOrWhiteSpace(request.HoTen))
            hoTen = request.HoTen.Trim();
        else if (string.IsNullOrWhiteSpace(hoTen))
            throw new AuthException(400, "Cần nhập họ tên giáo viên hoặc học viên.");

        return account with
        {
            TenDangNhap = tenDangNhap,
            Email = request.Email.Trim().ToLowerInvariant(),
            KyHieuVaiTro = request.KyHieuVaiTro,
            HoTen = hoTen
        };
    }

    private static TaiKhoanDto ThongTin(UserAccount account) => new(account.MaTaiKhoan, account.TenDangNhap,
        account.Email, account.HoTen, account.KyHieuVaiTro, account.DangHoatDong);
}
