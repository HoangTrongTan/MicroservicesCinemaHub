namespace Notification.Worker.Configuration;

public class EmailSettings
{
    public const string SectionName = "EmailSettings";
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
    public string FromName { get; set; } = "CinemaHub Tickets";
    public string FromAddress { get; set; } = "no-reply@cinemahub.vn";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseSsl { get; set; } = false;
}