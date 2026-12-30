using System.Security.Cryptography;
using System.Text;
using DAL;
using Microsoft.AspNetCore.Identity;
using Model;

namespace BLL;

public sealed class AuthService(
    IAccountRepository accounts,
    IPasswordHasher<UserAccount> passwordHasher,
    IAccessTokenService accessTokens,
    IPasswordResetEmailSender emailSender,
    PasswordResetOptions resetOptions,
    TimeProvider timeProvider) : IAuthService
{
    private static readonly UserAccount DummyAccount = new();
    private static readonly string DummyPasswordHash = new PasswordHasher<UserAccount>()
        .HashPassword(DummyAccount, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var account = new UserAccount
        {
            TenDangNhap = Normalize(request.TenDangNhap),
            Email = Normalize(request.Email),
            HoTen = request.HoTen.Trim(),
            KyHieuVaiTro = RoleNames.Student
        };
        account = account with { MatKhauMaHoa = passwordHasher.HashPassword(account, request.MatKhau) };
        var created = await accounts.TaoTaiKhoanAsync(account, cancellationToken)
            ?? throw new AuthException(409, "Tên đăng nhập hoặc email đã được sử dụng.");
        return accessTokens.Create(created);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var account = await accounts.TimTheoTenDangNhapAsync(Normalize(request.TenDangNhap), cancellationToken);
        var result = passwordHasher.VerifyHashedPassword(account ?? DummyAccount,
            account?.MatKhauMaHoa ?? DummyPasswordHash, request.MatKhau);
        if (account is null || !account.DangHoatDong || account.DaXoa || result == PasswordVerificationResult.Failed)
            throw new AuthException(401, "Thông tin đăng nhập không hợp lệ hoặc tài khoản đã bị khóa.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var updated = await accounts.CapNhatMatKhauMaHoaAsync(account.MaTaiKhoan, account.MatKhauMaHoa,
                passwordHasher.HashPassword(account, request.MatKhau), cancellationToken);
            if (!updated)
                throw new AuthException(401, "Thông tin tài khoản vừa thay đổi. Vui lòng đăng nhập lại.");
        }
        return accessTokens.Create(account);
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken)
    {
        var account = await accounts.TimTheoEmailAsync(Normalize(email), cancellationToken);
        if (account is null || !account.DangHoatDong || account.DaXoa)
            return;

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var ngayHetHan = timeProvider.GetUtcNow().AddMinutes(resetOptions.TokenLifetimeMinutes);
        if (await accounts.LuuTokenDatLaiMatKhauAsync(account.MaTaiKhoan, account.SecurityStamp, HashToken(token), ngayHetHan, cancellationToken))
            await emailSender.SendAsync(account.Email, resetOptions.FrontendUrl + "#token=" + token, ngayHetHan, cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var matKhauMaHoa = passwordHasher.HashPassword(new UserAccount(), request.MatKhauMoi);
        if (!await accounts.DatLaiMatKhauAsync(HashToken(request.Token), matKhauMaHoa, timeProvider.GetUtcNow(), cancellationToken))
            throw new AuthException(400, "Liên kết đặt lại mật khẩu không hợp lệ, đã hết hạn hoặc đã được sử dụng.");
    }

    public static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static string Normalize(string value) => value.Trim().ToLowerInvariant();
}
