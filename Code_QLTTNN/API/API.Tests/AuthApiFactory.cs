using BLL.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace API.Tests;

public sealed class TestClock : TimeProvider
{
    private DateTimeOffset now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan duration) => now = now.Add(duration);
}

public sealed class CapturedEmails : IPasswordResetEmailSender
{
    public List<(string Email, string Url)> Messages { get; } = [];
    public string LastToken => Messages[^1].Url.Split("#token=", StringSplitOptions.None)[1];
    public Task SendAsync(string email, string resetUrl, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        Messages.Add((email, resetUrl));
        return Task.CompletedTask;
    }
}

public sealed class AuthApiFactory(string connectionString = "", int requestsPerMinute = 1000) : WebApplicationFactory<Program>
{
    public CapturedEmails Emails { get; } = new();
    public TestClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Jwt:SigningKey"] = "OnlyForTests_8da53fbc3a4b4c7aaaee3360f9fd01e4",
            ["Authentication:RequestsPerMinute"] = requestsPerMinute.ToString()
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPasswordResetEmailSender>();
            services.AddSingleton<IPasswordResetEmailSender>(Emails);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
