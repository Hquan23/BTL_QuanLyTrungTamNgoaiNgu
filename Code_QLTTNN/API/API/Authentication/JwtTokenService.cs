using System.IdentityModel.Tokens.Jwt;
using System.Text;
using BLL;
using Microsoft.IdentityModel.Tokens;
using Model;

namespace API.Authentication;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "qlttnn-api";
    public string Audience { get; set; } = "qlttnn-client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 30;
}

public sealed class JwtTokenService(JwtOptions options, TimeProvider timeProvider) : IAccessTokenService
{
    public AuthResponse Create(UserAccount account)
    {
        var now = timeProvider.GetUtcNow();
        var ngayHetHan = now.AddMinutes(options.AccessTokenMinutes);
        var token = new JwtSecurityToken(
            issuer: options.Issuer, audience: options.Audience,
            claims:
            [
                new(JwtRegisteredClaimNames.Sub, account.MaTaiKhoan.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new(JwtRegisteredClaimNames.UniqueName, account.TenDangNhap),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new("role", account.KyHieuVaiTro),
                new("security_stamp", account.SecurityStamp.ToString())
            ],
            notBefore: now.UtcDateTime, expires: ngayHetHan.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)), SecurityAlgorithms.HmacSha256));
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), ngayHetHan, account.ToUserInfo());
    }
}
