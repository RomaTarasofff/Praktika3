using Microsoft.AspNetCore.Mvc;
using Praktika3.Models;
using Praktika3.Services;

namespace Praktika3.Controllers;

public sealed class NotificationsController(NotificationDispatcher dispatcher) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ComposeNotification());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ComposeNotification.MaxAttachmentBytes + 1024 * 1024)]
    public async Task<IActionResult> Index(ComposeNotification form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(form);

        var result = await dispatcher.SendAsync(form, cancellationToken);
        if (!result.Success)
        {
            ViewData["Failure"] = result.Message;
            return View(form);
        }

        ViewData["Success"] = result.Message;
        return View(new ComposeNotification { Channel = form.Channel });
    }
}
