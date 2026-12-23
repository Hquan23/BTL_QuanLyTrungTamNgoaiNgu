using BLL.Authentication;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace API.Services;

public sealed class SmtpPasswordResetEmailSender(
    IConfiguration configuration, IHostEnvironment environment, ILogger<SmtpPasswordResetEmailSender> logger)
    : IPasswordResetEmailSender
{
    public async Task SendAsync(string email, string resetUrl, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        using var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(configuration["Mail:From"] ?? "no-reply@qlttnn.local"));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = "Đặt lại mật khẩu — Trung tâm ngoại ngữ";
        message.Body = new TextPart("plain")
        {
            Text = $"Bạn vừa yêu cầu đặt lại mật khẩu. Mở liên kết sau để chọn mật khẩu mới:\n\n{resetUrl}\n\n" +
                   $"Liên kết chỉ sử dụng một lần và hết hạn lúc {expiresAt:HH:mm dd/MM/yyyy} UTC.\n" +
                   "Nếu bạn không yêu cầu thay đổi, hãy bỏ qua email này."
        };
        try
        {
            using var client = new SmtpClient();
            var security = configuration.GetValue("Mail:UseStartTls", !environment.IsDevelopment())
                ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
            await client.ConnectAsync(configuration["Mail:Host"] ?? "localhost",
                configuration.GetValue("Mail:Port", 1025), security, cancellationToken);
            var username = configuration["Mail:Username"];
            if (!string.IsNullOrWhiteSpace(username))
                await client.AuthenticateAsync(username, configuration["Mail:Password"] ?? string.Empty, cancellationToken);
            await client.SendAsync(FormatOptions.Default, new MailKit.SendRequest(message), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or SmtpCommandException or SmtpProtocolException
            or MailKit.Security.AuthenticationException or System.Net.Sockets.SocketException)
        {
            logger.LogError("Không gửi được email đặt lại mật khẩu. Kiểm tra cấu hình SMTP. Loại lỗi: {ErrorType}",
                exception.GetType().Name);
        }
    }
}
