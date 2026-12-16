using System.ComponentModel.DataAnnotations;

namespace Praktika3.Models;

public enum Channel
{
    Email = 1,
    Telegram = 2
}

public sealed class ComposeNotification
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
}
