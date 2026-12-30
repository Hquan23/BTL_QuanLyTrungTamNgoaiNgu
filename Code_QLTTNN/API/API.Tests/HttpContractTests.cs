using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace API.Tests;

public sealed class HttpContractTests
{
    [Fact]
    public async Task Current_user_requires_authentication()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData("invalid space", "valid@example.test", "valid-password-2026", "tenDangNhap")]
    [InlineData("valid_name", "invalid-email", "valid-password-2026", "email")]
    [InlineData("valid_name", "valid@example.test", "short", "matKhau")]
    public async Task Registration_validates_input_before_accessing_database(
        string tenDangNhap, string email, string matKhau, string truongLoi)
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new { tenDangNhap, email, matKhau, hoTen = "Học Viên" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(truongLoi, Assert.Single(body.GetProperty("errors").EnumerateObject()).Name);
    }

    [Fact]
    public async Task Authentication_endpoints_limit_request_frequency()
    {
        await using var factory = new AuthApiFactory(requestsPerMinute: 2);
        using var client = factory.CreateClient();
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/auth/login", new { })).StatusCode);
    }

    [Fact]
    public async Task Health_and_password_reset_page_are_available()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        var response = await client.GetAsync("/reset-password.html");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
    }
}
