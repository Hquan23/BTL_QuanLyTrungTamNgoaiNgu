using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using API.Authentication;
using BLL.Authentication;
using DAL.Authentication;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Model.Authentication;

namespace API.Tests;

public sealed class AuthApiTests(SqlTestDatabase database) : IClassFixture<SqlTestDatabase>
{
    private const string Password = "Student_Example_2026!";
    private const string NewPassword = "Replacement_Example_2026!";

    private static RegisterRequest Registration()
    {
        var suffix = Guid.NewGuid().ToString("N");
        return new RegisterRequest { Username = "hv_" + suffix, Email = suffix + "@example.test", FullName = "Nguyễn Học Viên", Password = Password };
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, RegisterRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static void Authenticate(HttpClient client, string token) => client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    [SqlFact]
    public async Task Register_creates_student_profile_and_hashed_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var auth = await RegisterAsync(client, request);
        Assert.Equal(RoleNames.Student, auth.User.Role);
        await using var connection = new SqlConnection(database.ConnectionString);
        var row = await connection.QuerySingleAsync<(string PasswordHash, string FullName)>("SELECT a.MatKhauMaHoa, h.HoTen FROM dbo.TaiKhoan a JOIN dbo.HocVien h ON h.MaTaiKhoan = a.MaTaiKhoan WHERE a.MaTaiKhoan = @Id", new { auth.User.Id });
        Assert.NotEqual(Password, row.PasswordHash);
        Assert.Equal(request.FullName, row.FullName);
        Authenticate(client, auth.AccessToken);
        var me = await client.GetFromJsonAsync<UserInfo>("/api/auth/me");
        Assert.Equal(auth.User, me);
    }

    [SqlFact]
    public async Task Register_rejects_duplicate_username_or_email_without_partial_profiles()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        var duplicateUsername = await client.PostAsJsonAsync("/api/auth/register", new { request.Username, email = Guid.NewGuid() + "@example.test", request.FullName, Password });
        var duplicateEmail = await client.PostAsJsonAsync("/api/auth/register", new { username = "hv_" + Guid.NewGuid().ToString("N"), request.Email, request.FullName, Password });
        Assert.Equal(HttpStatusCode.Conflict, duplicateUsername.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateEmail.StatusCode);
        await using var connection = new SqlConnection(database.ConnectionString);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.HocVien WHERE Email = @Email", new { request.Email }));
    }

    [SqlFact]
    public async Task Self_registration_uses_student_role()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var response = await client.PostAsJsonAsync("/api/auth/register", new { request.Username, request.Email, request.FullName, request.Password, role = RoleNames.Admin });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(RoleNames.Student, (await response.Content.ReadFromJsonAsync<AuthResponse>())!.User.Role);
    }

    [SqlFact]
    public async Task Login_accepts_normalized_username_and_rejects_wrong_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        var valid = await client.PostAsJsonAsync("/api/auth/login", new { username = "  " + request.Username.ToUpperInvariant() + "  ", Password });
        var invalid = await client.PostAsJsonAsync("/api/auth/login", new { request.Username, password = "wrong-password" });
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
    }

    [SqlFact]
    public async Task Locked_or_deleted_accounts_cannot_login_or_use_existing_sessions()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        foreach (var column in new[] { "DangHoatDong", "DaXoa" })
        {
            var request = Registration();
            var auth = await RegisterAsync(client, request);
            await using var connection = new SqlConnection(database.ConnectionString);
            await connection.ExecuteAsync($"UPDATE dbo.TaiKhoan SET {column} = @Value WHERE MaTaiKhoan = @Id", new { Value = column == "DaXoa", auth.User.Id });
            Authenticate(client, auth.AccessToken);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { request.Username, Password })).StatusCode);
            client.DefaultRequestHeaders.Authorization = null;
        }
    }

    [SqlFact]
    public async Task Forgot_password_returns_same_response_for_existing_and_unknown_email()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        var existing = await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = Guid.NewGuid() + "@example.test" });
        Assert.Equal(HttpStatusCode.Accepted, existing.StatusCode);
        Assert.Equal(existing.StatusCode, unknown.StatusCode);
        Assert.Equal(await existing.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        Assert.Single(factory.Emails.Messages);
        await using var connection = new SqlConnection(database.ConnectionString);
        var hash = await connection.QuerySingleAsync<string>("SELECT TokenHash FROM dbo.TokenDatLaiMatKhau WHERE MaTaiKhoan = (SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE Email = @Email)", new { request.Email });
        Assert.Equal(AuthService.HashToken(factory.Emails.LastToken), hash);
        Assert.NotEqual(factory.Emails.LastToken, hash);
    }

    [SqlFact]
    public async Task Reset_password_changes_login_revokes_sessions_and_consumes_all_reset_links()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var original = await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var firstToken = factory.Emails.LastToken;
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var secondToken = factory.Emails.LastToken;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/reset-password", new { token = firstToken, NewPassword })).StatusCode);
        foreach (var token in new[] { firstToken, secondToken })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/reset-password", new { token, NewPassword })).StatusCode);
        Authenticate(client, original.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { request.Username, Password })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { request.Username, password = NewPassword })).StatusCode);
    }

    [SqlFact]
    public async Task Expired_reset_link_does_not_change_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        factory.Clock.Advance(TimeSpan.FromHours(1));
        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = factory.Emails.LastToken, NewPassword });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { request.Username, Password })).StatusCode);
    }

    [SqlFact]
    public async Task Concurrent_reset_requests_only_change_password_once()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var hash = AuthService.HashToken(factory.Emails.LastToken);
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => repository.ResetPasswordAsync(hash, "replacement-hash-for-concurrency-test", DateTimeOffset.UtcNow, CancellationToken.None)));
        Assert.Equal(1, outcomes.Count(success => success));
    }

    [SqlFact]
    public async Task Logout_revokes_all_existing_sessions()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var auth = await RegisterAsync(client, request);
        Authenticate(client, auth.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { request.Username, Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [SqlFact]
    public async Task Jwt_validation_checks_expiration_and_audience()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var auth = await RegisterAsync(client, Registration());
        var options = factory.Services.GetRequiredService<JwtOptions>();
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(auth.AccessToken).Claims
            .Where(claim => claim.Type is "sub" or "unique_name" or "jti" or "role" or "security_stamp");
        foreach (var expired in new[] { true, false })
        {
            var token = new JwtSecurityToken(options.Issuer, expired ? options.Audience : "other-client", claims,
                DateTime.UtcNow.AddHours(-2), expired ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(10),
                new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)), SecurityAlgorithms.HmacSha256));
            Authenticate(client, new JwtSecurityTokenHandler().WriteToken(token));
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }
}
