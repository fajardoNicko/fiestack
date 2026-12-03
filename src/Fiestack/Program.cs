using Fiestack.Data;
using Fiestack.Services;

var builder = WebApplication.CreateBuilder(args);

var dbPath = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Database:Path"] ?? "App_Data/fiestack.db");
var db = new FiestackDb(dbPath);
db.EnsureCreated();

builder.Services.AddSingleton(db);
builder.Services.AddSingleton(sp => new FiestaService(db));

var app = builder.Build();

app.MapGet("/", (FiestaService svc) => $"Fiestack: {svc.Catalog.Count} festivals in {svc.Catalog.Categories.Length} categories.");

app.Logger.LogInformation("Fiestack database: {Path}", db.DatabasePath);
app.Run();

public partial class Program { }
