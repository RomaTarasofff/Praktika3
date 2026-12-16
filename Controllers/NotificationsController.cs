using Microsoft.AspNetCore.Mvc;
using Praktika3.Models;

namespace Praktika3.Controllers;

public sealed class NotificationsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ComposeNotification());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(ComposeNotification form) => View(form);
}
