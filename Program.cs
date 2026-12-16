using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using SimpleChat.Configuration;
using SimpleChat.Endpoints;
using SimpleChat.Logging;
using SimpleChat.Middleware;
using SimpleChat.Models;
using SimpleChat.Routing;
using SimpleChat.Services;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// Конфигурация (ЛР №6)
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["SimpleChat:Footer"] = "© SimpleChat"
});
builder.Configuration.AddXmlFile("settings.xml", optional: true, reloadOnChange: true);
builder.Configuration.AddIniFile("settings.ini", optional: true, reloadOnChange: true);
builder.Configuration.AddStartInfo();
builder.Configuration.AddCommandLine(args);

// Логирование: фильтры и собственный провайдер (ЛР №7)
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);
builder.Logging.AddFilter<ConsoleLoggerProvider>("MyApp", LogLevel.Debug);

string configuredPath = builder.Configuration["Logging:File:Path"];
string logPath = configuredPath != null ? configuredPath : "logs/app.log";
builder.Logging.AddFile(logPath);

// Сервисы и настройки (ПР №2, ЛР №2, ЛР №3, ЛР №6)
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
builder.Services.AddOptions<SimpleChatOptions>()
    .Bind(builder.Configuration.GetSection(SimpleChatOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IUserService, InMemoryUserService>();
builder.Services.AddSingleton<IUserStatsService, UserStatsService>();

builder.Services.AddKeyedSingleton<IOperationLogger, ConsoleOperationLogger>("console");
builder.Services.AddKeyedSingleton<IOperationLogger, FileOperationLogger>("file");

builder.Services.AddSingleton<CleanupService>();

builder.Services.AddRouting(options =>
{
    options.ConstraintMap.Add("positiveInt", typeof(PositiveIntRouteConstraint));
});

var app = builder.Build();

// Подписка на изменение настроек (ЛР №6)
var configLogger = app.Services.GetRequiredService<ILogger<Program>>();
var monitor = app.Services.GetRequiredService<IOptionsMonitor<SimpleChatOptions>>();
monitor.OnChange(o => configLogger.LogInformation("Настройки изменены: PageSize={PageSize}", o.PageSize));

// Обработка ошибок (первой в конвейере)
app.UseMiddleware<ErrorHandlingMiddleware>();

// Область логирования RequestId + логирование запросов (ЛР №7)
app.Use(async (context, next) =>
{
    var opLogger = context.RequestServices.GetRequiredKeyedService<IOperationLogger>("console");
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

    using (logger.BeginScope(new Dictionary<string, object>
    {
        ["RequestId"] = context.TraceIdentifier,
        ["Path"] = context.Request.Path.Value ?? ""
    }))
    {
        opLogger.Log($"Запрос: {context.Request.Method} {context.Request.Path}");
        logger.LogInformation("Начало обработки запроса");
        await next();
        logger.LogInformation("Запрос обработан, код {StatusCode}", context.Response.StatusCode);
    }
});

// Статические файлы (ЛР №4)
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".txt"] = "text/plain; charset=utf-8";
contentTypeProvider.Mappings[".myapp"] = "text/plain; charset=utf-8";

app.UseDefaultFiles();

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider,
    OnPrepareResponse = ctx =>
    {
        const int maxAge = 3600;
        ctx.Context.Response.Headers.Append("Cache-Control", $"public, max-age={maxAge}");
    }
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "ExtraStaticFiles")),
    RequestPath = "/extra",
    ContentTypeProvider = contentTypeProvider
});

// Базовые и DI маршруты (ПР №2, ЛР №2)
app.MapGet("/info", (IOptions<AppSettings> settings) =>
{
    var s = settings.Value;
    return $"Приложение: {s.AppName}, Версия: {s.Version}, Автор: {s.Author}";
});

app.MapGet("/stats", (IUserStatsService stats) =>
{
    int totalCount = stats.GetTotalCount();
    string lastUserName = stats.GetLastUserName();
    return $"Всего пользователей: {totalCount}. Последний пользователь: {lastUserName}";
});

app.MapGet("/log/console", ([FromKeyedServices("console")] IOperationLogger logger) =>
{
    logger.Log("Тестовое сообщение в консоль");
    return "Записано в консоль";
});

app.MapGet("/log/file", ([FromKeyedServices("file")] IOperationLogger logger) =>
{
    logger.Log("Тестовое сообщение в файл");
    return "Записано в файл";
});

app.MapGet("/cleanup", (CleanupService cleanup) =>
{
    cleanup.Cleanup();
    return "Очистка выполнена";
});

// Маршруты конфигурации (ЛР №6)
app.MapGet("/config/raw", (IConfiguration config) => new
{
    Title = config["SimpleChat:Title"],
    PageSize = config.GetValue<int>("SimpleChat:PageSize", 5),
    Connection = config.GetConnectionString("Default")
});

app.MapGet("/config/chat", (IOptions<SimpleChatOptions> options) => options.Value);
app.MapGet("/config/snapshot", (IOptionsSnapshot<SimpleChatOptions> snapshot) => snapshot.Value);
app.MapGet("/config/live", (IOptionsMonitor<SimpleChatOptions> m) => m.CurrentValue);
app.MapGet("/config/env", (IWebHostEnvironment env) => new { env.EnvironmentName, env.ContentRootPath });

app.MapGet("/config/sources", (IConfiguration config) =>
{
    var root = (IConfigurationRoot)config;
    return new
    {
        Title = config["SimpleChat:Title"],
        Footer = config["SimpleChat:Footer"],
        Providers = root.Providers.Select(p => p.ToString()).ToList()
    };
});

if (app.Environment.IsDevelopment())
{
    app.MapGet("/config/debug", (IConfiguration config) =>
        Results.Text(((IConfigurationRoot)config).GetDebugView()));
}

app.MapGet("/config/start", (IConfiguration config) => new
{
    StartedAt = config["Runtime:StartedAt"],
    Machine = config["Runtime:Machine"]
});

app.MapGet("/config/secret", (IConfiguration config) => new
{
    HasApiKey = !string.IsNullOrEmpty(config["Notification:ApiKey"])
});

// Маршруты логирования (ЛР №7)
app.MapGet("/log/levels", (ILogger<Program> logger) =>
{
    logger.LogTrace("Trace");
    logger.LogDebug("Debug");
    logger.LogInformation("Information");
    logger.LogWarning("Warning");
    logger.LogError("Error");
    logger.LogCritical("Critical");
    return "Смотрите консоль";
});

app.MapGet("/log/categories", (ILoggerFactory factory) =>
{
    var usersLogger = factory.CreateLogger("MyApp.Users");
    var adminLogger = factory.CreateLogger("MyApp.Admin");

    usersLogger.LogDebug("Debug из MyApp.Users");
    usersLogger.LogInformation("Info из MyApp.Users");
    adminLogger.LogDebug("Debug из MyApp.Admin");
    adminLogger.LogInformation("Info из MyApp.Admin");

    return "Категории проверены";
});

app.MapGet("/log/error", (ILogger<Program> logger) =>
{
    try
    {
        throw new InvalidOperationException("Тестовая ошибка SimpleChat");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Ошибка при обработке запроса {Path}", "/log/error");
        return Results.Problem("Внутренняя ошибка");
    }
});

app.MapUserEndpoints();

app.Run();