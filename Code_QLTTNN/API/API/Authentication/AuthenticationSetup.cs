using System.Security.Cryptography;
using System.Text;
using BLL;
using DAL;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Model;

namespace API.Authentication;

public static class AuthenticationSetup
{
    public static IServiceCollection AddApplicationAuthentication(this IServiceCollection services,
        IConfiguration configuration, IHostEnvironment environment)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.SigningKey) && environment.IsDevelopment())
            jwt.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32
            || string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience)
            || jwt.AccessTokenMinutes is < 5 or > 120)
            throw new InvalidOperationException("Cấu hình Jwt không hợp lệ: cần SigningKey tối thiểu 32 byte, Issuer, Audience và AccessTokenMinutes từ 5–120.");

        var reset = configuration.GetSection("PasswordReset").Get<PasswordResetOptions>() ?? new();
        if (!Uri.TryCreate(reset.FrontendUrl, UriKind.Absolute, out var resetUri)
            || resetUri.Scheme is not ("https" or "http")
            || (!environment.IsDevelopment() && !environment.IsEnvironment("Testing") && resetUri.Scheme != "https")
            || !string.IsNullOrEmpty(resetUri.Fragment) || !string.IsNullOrEmpty(resetUri.Query)
            || reset.TokenLifetimeMinutes is < 5 or > 60)
            throw new InvalidOperationException("Cấu hình PasswordReset cần URL hợp lệ (HTTPS khi triển khai) và thời hạn từ 5–60 phút.");

        services.AddSingleton(jwt);
        services.AddSingleton(reset);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccessTokenService, JwtTokenService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = jwt.Issuer,
                ValidateAudience = true, ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30), NameClaimType = "unique_name", RoleClaimType = "role"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    if (!long.TryParse(context.Principal?.FindFirst("sub")?.Value, out var maTaiKhoan)
                        || !Guid.TryParse(context.Principal?.FindFirst("security_stamp")?.Value, out var stamp))
                    {
                        context.Fail("Thông tin phiên đăng nhập không hợp lệ.");
                        return;
                    }
                    var repository = context.HttpContext.RequestServices.GetRequiredService<IAccountRepository>();
                    var account = await repository.TimTheoMaTaiKhoanAsync(maTaiKhoan, context.HttpContext.RequestAborted);
                    if (account is null || !account.DangHoatDong || account.DaXoa || account.SecurityStamp != stamp
                        || account.KyHieuVaiTro != context.Principal?.FindFirst("role")?.Value)
                        context.Fail("Phiên đăng nhập đã hết hiệu lực.");
                }
            };
        });
        services.DangKyQuyen();
        services.AddScoped<QuanLyTaiKhoanService>();
        services.AddScoped<PhamViLopHocRepository>();
        return services;
    }
}
