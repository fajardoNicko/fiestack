using Fiestack.Data;
using Fiestack.Infrastructure;
using Fiestack.Services;

var builder = WebApplication.CreateBuilder(args);

var dbPath = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Database:Path"] ?? "App_Data/fiestack.db");
var db = new FiestackDb(dbPath);
db.EnsureCreated();

builder.Services.AddSingleton(db);
builder.Services.AddSingleton(sp => new FiestaService(db));
builder.Services.AddScoped<NavigationSession>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.Cookie.Name = ".Fiestack.Nav";
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.IdleTimeout = TimeSpan.FromHours(8);
});
builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.Use((context, next) =>
{
    Visitor.Id(context);
    return next();
});
app.MapControllers();

app.Logger.LogInformation("Fiestack database: {Path}", db.DatabasePath);
app.Run();

public partial class Program { }
