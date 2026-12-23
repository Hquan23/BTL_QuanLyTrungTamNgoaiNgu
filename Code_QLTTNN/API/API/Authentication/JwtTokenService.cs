using System.IdentityModel.Tokens.Jwt;
using System.Text;
using BLL.Authentication;
using Microsoft.IdentityModel.Tokens;
using Model.Authentication;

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
        var expiresAt = now.AddMinutes(options.AccessTokenMinutes);
        var token = new JwtSecurityToken(
            issuer: options.Issuer, audience: options.Audience,
            claims:
            [
                new(JwtRegisteredClaimNames.Sub, account.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new(JwtRegisteredClaimNames.UniqueName, account.Username),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new("role", account.Role),
                new("security_stamp", account.SecurityStamp.ToString())
            ],
            notBefore: now.UtcDateTime, expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)), SecurityAlgorithms.HmacSha256));
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt, account.ToUserInfo());
    }
}
