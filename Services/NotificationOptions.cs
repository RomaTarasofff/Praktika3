namespace Praktika3.Services;

public sealed class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string FromAddress { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class TelegramOptions
{
    public string ApiBaseUrl { get; set; } = "https://api.telegram.org/";
    public string BotToken { get; set; } = "";
}
