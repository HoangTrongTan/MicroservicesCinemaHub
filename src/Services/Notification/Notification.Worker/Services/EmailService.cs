namespace Notification.Worker.Services;

public class EmailService
    //IOptions<T> là cơ chế Options pattern của .NET, cấu hình trong appsetting
    (IOptions<EmailSettings> options,
    ILogger<EmailService> logger)
{
    private readonly EmailSettings _settings = options.Value;
    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        (string FileName, byte[] Content, string ContentType)? attachment = null,
        CancellationToken ct = default)
    {
        //MIME là chuẩn định dạng nội dung cho email và web
        //Content-Type: multipart/mixed; boundary="xyz"
        //Content-Type: text/html; charset=utf-8
        //Content-Type: application/pdf
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        var builder = new BodyBuilder { HtmlBody = htmlBody };
        //check attachment có null kh nếu kh thì gán vào file
        if (attachment is { } file)
        {
            builder.Attachments.Add(file.FileName, file.Content, ContentType.Parse(file.ContentType));
        }

        message.Body = builder.ToMessageBody();

        //SmtpClient là IDisposable, nên dùng using để giải phóng socket.
        using var client = new SmtpClient();
        var secureOption = _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;

        await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, secureOption, ct);

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);
        }

        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);

        logger.LogInformation("📧 Đã gửi mail '{Subject}' tới {Email}", subject, toEmail);
    }
}