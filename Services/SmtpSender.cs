using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using Praktika3.Models;

namespace Praktika3.Services;

public sealed class SmtpSender(IOptions<SmtpOptions> options)
{
    public async Task<SendResult> SendAsync(ComposeNotification form, CancellationToken requestAborted)
    {
        var settings = options.Value;
        var isGmail = string.Equals(settings.Host, "smtp.gmail.com", StringComparison.OrdinalIgnoreCase);
        var username = settings.Username.Trim();
        var password = isGmail ? settings.Password.Replace(" ", "") : settings.Password;
        var from = string.IsNullOrWhiteSpace(settings.FromAddress) ? username : settings.FromAddress.Trim();

        if (isGmail && (settings.Port != 587 || !settings.UseStartTls))
            return new(false, "Для Gmail в этом приложении нужен порт 587 с STARTTLS.");

        if (isGmail && !MailAddress.TryCreate(username, out _))
            return new(false, "Укажите адрес аккаунта Gmail в параметре Smtp:Username.");

        if (isGmail && string.IsNullOrWhiteSpace(password))
            return new(false, "Добавьте пароль приложения Google в параметр Smtp:Password через секреты пользователя.");

        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Port is < 1 or > 65535
            || !MailAddress.TryCreate(from, out var sender))
            return new(false, "Укажите SMTP-сервер, порт и адрес отправителя в конфигурации.");

        if (username.Length > 0 && string.IsNullOrEmpty(password))
            return new(false, "SMTP-аутентификация требует пароль в конфигурации.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        try
        {
            using var message = new MailMessage
            {
                From = sender,
                Subject = form.Subject?.Trim(),
                Body = form.Message,
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8
            };
            message.To.Add(new MailAddress(form.Recipient.Trim()));

            if (form.Attachment is { } file)
            {
                var attachment = new Attachment(file.OpenReadStream(),
                    NotificationDispatcher.AttachmentName(file), "application/octet-stream");
                message.Attachments.Add(attachment);
            }

            using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.UseStartTls };
            if (username.Length > 0)
                client.Credentials = new NetworkCredential(username, password);

            await client.SendMailAsync(message, timeout.Token);
            return new(true, "Письмо принято SMTP-сервером.");
        }
        catch (SmtpException exception) when (isGmail && ((int)exception.StatusCode is 530 or 534 or 535))
        {
            return new(false, "Gmail отклонил вход. Проверьте адрес отправителя и пароль приложения Google.");
        }
        catch (SmtpException)
        {
            return new(false, "SMTP-сервер отклонил запрос или недоступен. Проверьте адрес и параметры SMTP.");
        }
        catch (OperationCanceledException)
        {
            return new(false, "Ожидание ответа SMTP прервано. Статус доставки неизвестен.");
        }
        catch (IOException)
        {
            return new(false, "Не удалось прочитать вложение.");
        }
    }
}
