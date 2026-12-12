namespace SiteAvailableScanner.Infrastructure;

public class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>
    /// true - отправлять письма через SMTP.
    /// false - только писать их в лоu.
    /// </summary>
    public bool UseSmtp { get; set; } = false;

    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }

    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Site Monitor";
}