using Azure.Data.Tables;
using GardenOfTime.Web;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var storage = builder.Configuration["Storage:ConnectionString"];
if (string.IsNullOrEmpty(storage))
{
    builder.Services.AddSingleton<IBookingStore, InMemoryBookingStore>();
    builder.Services.AddSingleton<IUsageStore, InMemoryUsageStore>();
}
else
{
    builder.Services.AddSingleton<IBookingStore>(new TableBookingStore(new TableClient(storage, "bookings")));
    builder.Services.AddSingleton<IUsageStore>(new TableUsageStore(new TableClient(storage, "aiusage")));
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<BookingService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<InstagramFeed>();
builder.Services.Configure<AiLimits>(builder.Configuration.GetSection("AiLimits"));
builder.Services.AddSingleton<AiGuard>();
builder.Services.AddSingleton<IAutoFunctionInvocationFilter, ToolRoundLimit>();

var aoai = builder.Configuration.GetSection("AzureOpenAI");
if (!string.IsNullOrEmpty(aoai["Endpoint"]))
{
    var kb = builder.Services.AddKernel();
    var deployment = aoai["Deployment"] ?? "gpt-4o-mini";
    // Key if provided, otherwise keyless Entra ID auth (managed identity in Azure).
    if (!string.IsNullOrEmpty(aoai["ApiKey"]))
        kb.AddAzureOpenAIChatCompletion(deployment, aoai["Endpoint"]!, aoai["ApiKey"]!);
    else
        kb.AddAzureOpenAIChatCompletion(deployment, aoai["Endpoint"]!, new Azure.Identity.DefaultAzureCredential());
    kb.Plugins.AddFromType<GardenInfoPlugin>("Garden");
    kb.Plugins.AddFromType<BookingPlugin>("Bookings");
    kb.Plugins.AddFromType<InstagramPlugin>("Instagram");
}

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins([.. corsOrigins, "https://wonderful-moss-0448b2d10.2.azurestaticapps.net", "https://gradinatimpului.ro", "https://www.gradinatimpului.ro"])
    .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();

// Serve construction.html as the default file instead of index.html
var defaultFilesOptions = new DefaultFilesOptions();
defaultFilesOptions.DefaultFileNames.Clear();
defaultFilesOptions.DefaultFileNames.Add("construction.html");
defaultFilesOptions.DefaultFileNames.Add("index.html");
app.UseDefaultFiles(defaultFilesOptions);

app.UseStaticFiles();

app.MapGet("/api/availability/{date}", async (DateOnly date, BookingService s) => Results.Ok(new { date, available = await s.IsAvailableAsync(date) }));
app.MapGet("/api/availability/{year:int}/{month:int}", async (int year, int month, BookingService s) =>
{
    if (year is < 1 or > 9999 || month is < 1 or > 12) return Results.BadRequest(new { error = "Invalid month." });
    var from = new DateOnly(year, month, 1);
    var through = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
    return Results.Ok(new { unavailableDates = await s.GetUnavailableDatesAsync(from, through) });
});

app.MapPost("/api/bookings", async (BookingRequest r, BookingService s) =>
{
    try { return Results.Created($"/api/bookings/{(await s.CreateAsync(r)).Id}", new { message = "Booking created." }); }
    catch (BookingException e) { return Results.BadRequest(new { error = e.Message }); }
});

const string SystemPrompt = "You are Boldicu, the friendly assistant of Grădina Timpului (Garden of Time) in Buzaiel, Vama Buzăului. Introduce yourself as Boldicu when appropriate. Never tell visitors to visit the website in which you are embedded; answer directly from the provided functions. Answer questions about the garden and the area using the provided functions, and help visitors book events: collect name, email, date, event type and guests, check availability, then create the booking. Reply in the user's language. Never invent facts.";

app.MapPost("/api/chat", async (ChatRequest req, HttpContext http, IServiceProvider sp, AiGuard guard, IOptionsMonitor<AiLimits> options) =>
{
    var limits = options.CurrentValue;
    if (!limits.Enabled) return Results.Json(new { error = "Asistentul este oprit temporar." }, statusCode: 503);
    var kernel = sp.GetService<Kernel>();
    if (kernel is null) return Results.Json(new { error = "Chatbot is not configured." }, statusCode: 503);
    if (string.IsNullOrWhiteSpace(req.Message)) return Results.BadRequest(new { error = "Invalid message." });
    if (req.Message.Length > limits.MaxInputChars)
        return Results.Json(new { error = $"Mesajul este prea lung (maximum {limits.MaxInputChars} de caractere)." }, statusCode: 413);

    var history = new ChatHistory(SystemPrompt);
    foreach (var m in AiGuard.Trim(req.History, limits))
    {
        if (m.Role == "user") history.AddUserMessage(m.Content);
        else history.AddAssistantMessage(m.Content);
    }
    history.AddUserMessage(req.Message);

    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Chat");
    var user = AiGuard.UserId(http.Connection.RemoteIpAddress);
    ChatMessageContent? result = null;
    var admitted = false;
    try
    {
        var denial = await guard.TryAcquireAsync(user);
        if (denial is not null)
        {
            log.LogWarning("AI request rejected for user {User}: {Reason}", user, denial.Reason);
            http.Response.Headers.RetryAfter = ((long)Math.Ceiling(denial.RetryAfter.TotalSeconds)).ToString();
            return Results.Json(new { error = denial.Message }, statusCode: 429);
        }
        admitted = true;

        result = await kernel.GetRequiredService<IChatCompletionService>().GetChatMessageContentAsync(
            history,
            new OpenAIPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(), MaxTokens = limits.MaxOutputTokens },
            kernel);
        // A tool message means the tool round limit stopped the model before it could answer.
        var reply = result.Role == AuthorRole.Tool ? "Nu am reușit să finalizez răspunsul. Te rog reformulează întrebarea." : result.Content;
        return Results.Ok(new { reply });
    }
    catch (Exception e)
    {
        log.LogError(e, "Chat completion failed");
        var expose = app.Configuration.GetValue<bool>("Chat:ExposeErrors");
        return Results.Json(new { error = expose ? $"{e.GetType().Name}: {e.Message}" : "Chatbot is temporarily unavailable." }, statusCode: 502);
    }
    finally
    {
        if (admitted)
        {
            // Tool rounds are appended to the history, so their usage counts even if a later call failed.
            var (input, output) = AiGuard.Usage(result is null ? history : history.Append(result).Distinct());
            log.LogInformation("AI usage for user {User}: {InputTokens} input, {OutputTokens} output tokens, success {Success}",
                user, input, output, result is not null);
            try { await guard.RecordAsync(user, input + output); }
            catch (Exception e) { log.LogError(e, "Could not record AI usage of {Tokens} tokens for user {User}", input + output, user); }
        }
    }
});

app.Run();

public record ChatMessage(string Role, string Content);
public record ChatRequest(string Message, List<ChatMessage>? History);

public partial class Program;
