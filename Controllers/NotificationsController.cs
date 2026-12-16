using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Praktika3.Models;
using Praktika3.Services;

namespace Praktika3.Controllers;

public sealed class NotificationsController(
    NotificationDispatcher dispatcher, NotificationJournal journal, ILogger<NotificationsController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index(Channel channel = Channel.Email) =>
        View(new ComposeNotification { Channel = Enum.IsDefined(channel) ? channel : Channel.Email });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ComposeNotification.MaxAttachmentBytes + 1024 * 1024)]
    public async Task<IActionResult> Index(ComposeNotification form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(form);

        var result = await dispatcher.SendAsync(form, cancellationToken);
        try
        {
            await journal.AppendAsync(new JournalEntry(DateTimeOffset.UtcNow, form.Channel,
                form.Recipient.Trim(), result.Success, result.Message));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Could not write notification journal.");
            TempData["JournalWarning"] = "Не удалось записать операцию в журнал.";
        }

        if (!result.Success)
        {
            ViewData["Failure"] = result.Message;
            return View(form);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index), new { channel = form.Channel });
    }

    [HttpGet]
    public async Task<IActionResult> Journal(CancellationToken cancellationToken)
    {
        try
        {
            return View(new JournalPage(await journal.RecentAsync(cancellationToken), false));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogError(exception, "Could not read notification journal.");
            return View(new JournalPage([], true));
        }
    }
}
