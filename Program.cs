using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Praktika3.Models;
using Praktika3.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = ComposeNotification.MaxAttachmentBytes + 1024 * 1024);
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection("Telegram"));
builder.Services.AddSingleton(_ => new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
{
    Timeout = TimeSpan.FromSeconds(20)
});
builder.Services.AddScoped<SmtpSender>();
builder.Services.AddScoped<TelegramSender>();
builder.Services.AddScoped<NotificationDispatcher>();
builder.Services.AddSingleton<NotificationJournal>();

var app = builder.Build();
app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Notifications}/{action=Index}/{id?}");
app.Run();


