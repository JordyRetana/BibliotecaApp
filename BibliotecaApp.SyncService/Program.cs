using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Infrastructure.Data;
using BibliotecaApp.Infrastructure.Services;
using BibliotecaApp.SyncService;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

// ── Configuración de bases de datos ──────────────────────────────────────────
var dbConfig = builder.Configuration.GetSection("Database");

static string BuildConnectionString(IConfigurationSection section) =>
    $"Host={section["Host"]};Port={section["Port"]};Database={section["Name"]};Username={section["User"]};Password={section["Password"]};";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(BuildConnectionString(dbConfig.GetSection("Local"))));

builder.Services.AddDbContext<CloudDbContext>(options =>
    options.UseNpgsql(BuildConnectionString(dbConfig.GetSection("Cloud"))));

// ── Servicios ─────────────────────────────────────────────────────────────────
builder.Services.AddScoped<ISyncService, SyncService>();

// ── BackgroundService ─────────────────────────────────────────────────────────
builder.Services.AddHostedService<SyncBackgroundService>();

var host = builder.Build();
host.Run();
