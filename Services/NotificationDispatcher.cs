using Praktika3.Models;

namespace Praktika3.Services;

public sealed record SendResult(bool Success, string Message);

public sealed class NotificationDispatcher(SmtpSender smtp, TelegramSender telegram)
{
    public Task<SendResult> SendAsync(ComposeNotification form, CancellationToken cancellationToken) =>
        form.Channel switch
        {
            Channel.Email => smtp.SendAsync(form, cancellationToken),
            Channel.Telegram => telegram.SendAsync(form, cancellationToken),
            _ => Task.FromResult(new SendResult(false, "Канал отправки не поддерживается."))
        };

    internal static string AttachmentName(IFormFile file)
    {
        var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
        var clean = new string(name.Where(c => !char.IsControl(c) && c is not '"' and not ':').ToArray());
        return string.IsNullOrWhiteSpace(clean) ? "attachment" : clean;
    }
}
