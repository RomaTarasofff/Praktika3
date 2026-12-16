using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Praktika3.Models;

namespace Praktika3.Services;

public sealed class TelegramSender(HttpClient http, IOptions<TelegramOptions> options, IHostEnvironment environment)
{
    public async Task<SendResult> SendAsync(ComposeNotification form, CancellationToken requestAborted)
    {
        var settings = options.Value;
        if (!Regex.IsMatch(settings.BotToken, @"\A[0-9]+:[A-Za-z0-9_-]+\z"))
            return new(false, "Укажите токен Telegram-бота в конфигурации.");

        if (!Uri.TryCreate(settings.ApiBaseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var api)
            || (api.Scheme != "https" && !(environment.IsDevelopment() && api.IsLoopback && api.Scheme == "http"))
            || !string.IsNullOrEmpty(api.UserInfo) || !string.IsNullOrEmpty(api.Query)
            || !string.IsNullOrEmpty(api.Fragment))
            return new(false, "Укажите корректный HTTPS-адрес Telegram Bot API.");

        try
        {
            using var content = new MultipartFormDataContent();
            var recipient = form.Recipient.Trim();
            using var response = form.Attachment is { } file
                ? await SendDocumentAsync(api, settings.BotToken, recipient, form.Message, file, content, requestAborted)
                : await http.PostAsJsonAsync(new Uri(api, $"./bot{settings.BotToken}/sendMessage"),
                    new { chat_id = recipient, text = form.Message }, requestAborted);

            if (!response.IsSuccessStatusCode)
                return new(false, $"Telegram отклонил запрос (HTTP {(int)response.StatusCode}). Проверьте получателя и доступ бота.");

            await using var stream = await response.Content.ReadAsStreamAsync(requestAborted);
            using var result = await JsonDocument.ParseAsync(stream, cancellationToken: requestAborted);
            var success = result.RootElement.ValueKind == JsonValueKind.Object
                && result.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True;
            return success ? new(true, "Telegram принял уведомление.")
                : new(false, "Telegram не подтвердил отправку. Проверьте получателя и доступ бота.");
        }
        catch (OperationCanceledException)
        {
            return new(false, "Ожидание ответа Telegram прервано. Статус доставки неизвестен.");
        }
        catch (HttpRequestException)
        {
            return new(false, "Не удалось соединиться с Telegram Bot API.");
        }
        catch (JsonException)
        {
            return new(false, "Telegram вернул ответ в неожиданном формате.");
        }
        catch (IOException)
        {
            return new(false, "Не удалось прочитать вложение или ответ Telegram.");
        }
    }

    private Task<HttpResponseMessage> SendDocumentAsync(
        Uri api, string token, string chatId, string caption, IFormFile file,
        MultipartFormDataContent content, CancellationToken cancellationToken)
    {
        var document = new StreamContent(file.OpenReadStream());
        document.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(document, "document", NotificationDispatcher.AttachmentName(file));
        content.Add(new StringContent(chatId), "chat_id");
        content.Add(new StringContent(caption), "caption");
        return http.PostAsync(new Uri(api, $"./bot{token}/sendDocument"), content, cancellationToken);
    }
}

