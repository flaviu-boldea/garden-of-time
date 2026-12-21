using Azure.Data.Tables;
using GardenOfTime.Web;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

var builder = WebApplication.CreateBuilder(args);

var storage = builder.Configuration["Storage:ConnectionString"];
if (string.IsNullOrEmpty(storage))
    builder.Services.AddSingleton<IBookingStore, InMemoryBookingStore>();
else
    builder.Services.AddSingleton<IBookingStore>(new TableBookingStore(new TableClient(storage, "bookings")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<BookingService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<InstagramFeed>();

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

app.MapPost("/api/chat", async (ChatRequest req, IServiceProvider sp) =>
{
    var kernel = sp.GetService<Kernel>();
    if (kernel is null) return Results.Json(new { error = "Chatbot is not configured." }, statusCode: 503);
    if (string.IsNullOrWhiteSpace(req.Message) || req.Message.Length > 2000) return Results.BadRequest(new { error = "Invalid message." });

    var history = new ChatHistory(SystemPrompt);
    foreach (var m in (req.History ?? []).TakeLast(20))
    {
        if (m.Role == "user") history.AddUserMessage(m.Content);
        else if (m.Role == "assistant") history.AddAssistantMessage(m.Content);
    }
    history.AddUserMessage(req.Message);

    try
    {
        var result = await kernel.GetRequiredService<IChatCompletionService>().GetChatMessageContentAsync(
            history,
            new OpenAIPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto() },
            kernel);
        return Results.Ok(new { reply = result.Content });
    }
    catch (Exception e)
    {
        sp.GetRequiredService<ILoggerFactory>().CreateLogger("Chat").LogError(e, "Chat completion failed");
        var expose = app.Configuration.GetValue<bool>("Chat:ExposeErrors");
        return Results.Json(new { error = expose ? $"{e.GetType().Name}: {e.Message}" : "Chatbot is temporarily unavailable." }, statusCode: 502);
    }
});

app.Run();

public record ChatMessage(string Role, string Content);
public record ChatRequest(string Message, List<ChatMessage>? History);

public partial class Program;
