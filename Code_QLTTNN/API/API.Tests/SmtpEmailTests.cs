using System.Net;
using System.Net.Sockets;
using System.Text;
using API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace API.Tests;

public sealed class SmtpEmailTests
{
    [Fact]
    public async Task Email_sender_delivers_password_reset_link_to_local_smtp_server()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var receiving = ReceiveAsync(listener, timeout.Token);
        await using var factory = new AuthApiFactory();
        var environment = factory.Services.GetRequiredService<IWebHostEnvironment>();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mail:Host"] = "127.0.0.1", ["Mail:Port"] = port.ToString(), ["Mail:UseStartTls"] = "false"
        }).Build();
        var sender = new SmtpPasswordResetEmailSender(configuration, environment, NullLogger<SmtpPasswordResetEmailSender>.Instance);
        const string resetUrl = "http://localhost:8080/reset-password.html#token=local-test-token";
        await sender.SendAsync("student@example.test", resetUrl, DateTimeOffset.UtcNow.AddMinutes(15), timeout.Token);
        var mime = await receiving;
        using var message = MimeKit.MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(mime)));
        Assert.Contains(resetUrl, message.TextBody);
        Assert.Equal("student@example.test", message.To.Mailboxes.Single().Address);
    }

    private static async Task<string> ReceiveAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 localhost ESMTP test");
        var content = new StringBuilder();
        var readingData = false;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (readingData)
            {
                if (line == ".")
                {
                    readingData = false;
                    await writer.WriteLineAsync("250 accepted");
                }
                else content.AppendLine(line.StartsWith("..", StringComparison.Ordinal) ? line[1..] : line);
            }
            else if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase))
                await writer.WriteLineAsync("250 localhost");
            else if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
            {
                readingData = true;
                await writer.WriteLineAsync("354 End with a dot");
            }
            else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("221 bye");
                break;
            }
            else await writer.WriteLineAsync("250 OK");
        }
        return content.ToString();
    }
}
