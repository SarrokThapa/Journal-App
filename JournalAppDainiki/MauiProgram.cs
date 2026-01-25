using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using JournalAppDainiki.Data.Database;
using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Services;

namespace JournalAppDainiki
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            // Register DbContext with SQLite
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "dainiki.db");
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"));

            // Register Repositories
            builder.Services.AddScoped<IJournalRepository, JournalRepository>();
            builder.Services.AddScoped<ITagRepository, TagRepository>();
            builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();

            // Register Services
            builder.Services.AddScoped<JournalService>();
            builder.Services.AddScoped<AnalyticsService>();
            builder.Services.AddScoped<StreakService>();
            builder.Services.AddScoped<ExportService>();
            builder.Services.AddScoped<SecurityService>();
            builder.Services.AddScoped<ThemeService>();
            builder.Services.AddScoped<SearchService>();
            builder.Services.AddScoped<DatabaseMigrationService>();

            // Register Blazor components
            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            // Initialize database
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated(); // Creates database if it doesn't exist
                var migrator = scope.ServiceProvider.GetRequiredService<DatabaseMigrationService>();
                migrator.ApplyAsync().GetAwaiter().GetResult();
            }

            return app;
        }
    }
}
