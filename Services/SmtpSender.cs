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
        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Port is < 1 or > 65535
            || !MailAddress.TryCreate(settings.FromAddress, out var sender))
            return new(false, "Укажите SMTP-сервер, порт и адрес отправителя в конфигурации.");

        if (!string.IsNullOrWhiteSpace(settings.Username) && string.IsNullOrEmpty(settings.Password))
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
            if (!string.IsNullOrWhiteSpace(settings.Username))
                client.Credentials = new NetworkCredential(settings.Username, settings.Password);

            await client.SendMailAsync(message, timeout.Token);
            return new(true, "Письмо принято SMTP-сервером.");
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
