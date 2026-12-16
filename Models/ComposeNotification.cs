using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Praktika3.Models;

public enum Channel
{
    Email = 1,
    Telegram = 2
}

public sealed class ComposeNotification : IValidatableObject
{
    public const int MaxAttachmentBytes = 10 * 1024 * 1024;
    public const int MaxMessageLength = 4000;

    [EnumDataType(typeof(Channel), ErrorMessage = "Выберите канал отправки.")]
    public Channel Channel { get; set; } = Channel.Email;

    [Required(ErrorMessage = "Укажите получателя.")]
    [StringLength(254, ErrorMessage = "Допускается до 254 символов.")]
    public string Recipient { get; set; } = "";

    [StringLength(200, ErrorMessage = "Тема должна содержать до 200 символов.")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Введите текст сообщения.")]
    [StringLength(MaxMessageLength, ErrorMessage = "Допускается до 4000 символов.")]
    public string Message { get; set; } = "";

    public IFormFile? Attachment { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Channel == Channel.Email)
        {
            var email = Recipient?.Trim();
            if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
                yield return new ValidationResult("Введите один корректный адрес email.", [nameof(Recipient)]);

            if (string.IsNullOrWhiteSpace(Subject) || Subject.Contains('\r') || Subject.Contains('\n'))
                yield return new ValidationResult("Введите тему письма одной строкой.", [nameof(Subject)]);
        }

        if (Channel == Channel.Telegram)
        {
            var chat = Recipient?.Trim() ?? "";
            var validId = Regex.IsMatch(chat, @"\A-?[0-9]{1,19}\z")
                && long.TryParse(chat, out var chatId) && chatId != 0;
            var validUsername = Regex.IsMatch(chat, @"\A@[A-Za-z][A-Za-z0-9_]{3,31}\z");
            if (!validId && !validUsername)
                yield return new ValidationResult("Укажите числовой chat_id или имя в формате @username.", [nameof(Recipient)]);

            if (Attachment is not null && Message?.Length > 1024)
                yield return new ValidationResult("С вложением Telegram принимает до 1024 символов текста.", [nameof(Message)]);
        }

        if (Attachment is not null && (Attachment.Length == 0 || Attachment.Length > MaxAttachmentBytes))
            yield return new ValidationResult("Выберите непустой файл размером до 10 МиБ.", [nameof(Attachment)]);
    }
}
