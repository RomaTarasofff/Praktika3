using Praktika3.Controllers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var app = builder.Build();
app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Notifications}/{action=Index}/{id?}");
app.Run();
