using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using ChatTokenUsage = OpenAI.Chat.ChatTokenUsage;

namespace GardenOfTime.Web;

/// <summary>Limits for the AI chat, bound from the "AiLimits" configuration section. A limit of 0 blocks all requests.</summary>
public class AiLimits
{
    public bool Enabled { get; set; } = false;
    public int MaxInputChars { get; set; } = 2000;
    public int MaxHistoryMessages { get; set; } = 10;
    public int MaxHistoryChars { get; set; } = 8000;
    public int MaxOutputTokens { get; set; } = 800;
    public int MaxToolRounds { get; set; } = 5;
    public int UserRequestsPerMinute { get; set; } = 10;
    public int UserRequestsPerDay { get; set; } = 100;
    public int GlobalRequestsPerMinute { get; set; } = 60;
    public int GlobalRequestsPerDay { get; set; } = 1000;
    public long UserTokensPerDay { get; set; } = 100_000;
    public long UserTokensPerMonth { get; set; } = 1_000_000;
    public long GlobalTokensPerDay { get; set; } = 1_000_000;
    public long GlobalTokensPerMonth { get; set; } = 10_000_000;
}

public record AiDenial(string Reason, string Message, TimeSpan RetryAfter);

/// <summary>Enforces request rate limits (per instance, fixed UTC windows) and token budgets.</summary>
public class AiGuard(IOptionsMonitor<AiLimits> options, IUsageStore usage, TimeProvider time)
{
    private const string Global = "global";
    private readonly object _lock = new();
    private readonly Dictionary<string, int> _perMinute = [];
    private readonly Dictionary<string, int> _perDay = [];
    private DateTime _minute, _day;

    /// <summary>Pseudonymous user key derived from the client address (IPv6 is grouped by /64).</summary>
    public static string UserId(IPAddress? address)
    {
        if (address is null) return "unknown";
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetworkV6) bytes = bytes[..8];
        return Convert.ToHexString(SHA256.HashData(bytes))[..16];
    }

    /// <summary>Returns null and counts the request if it is allowed, otherwise the reason it is not.</summary>
    public async Task<AiDenial?> TryAcquireAsync(string user)
    {
        var limits = options.CurrentValue;
        var now = time.GetUtcNow().UtcDateTime;
        var today = now.Date;
        var tomorrow = today.AddDays(1) - now;
        var nextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1) - now;

        var day = Day(now);
        var month = Month(now);
        if (await usage.GetTokensAsync(month, Global) >= limits.GlobalTokensPerMonth)
            return new("global-monthly-tokens", "Asistentul a atins limita lunară de utilizare. Revino luna viitoare sau folosește pagina de contact.", nextMonth);
        if (await usage.GetTokensAsync(day, Global) >= limits.GlobalTokensPerDay)
            return new("global-daily-tokens", "Asistentul a atins limita zilnică de utilizare. Te rugăm să revii mâine.", tomorrow);
        if (await usage.GetTokensAsync(month, user) >= limits.UserTokensPerMonth)
            return new("user-monthly-tokens", "Ai atins limita lunară de utilizare a asistentului. Revino luna viitoare sau folosește pagina de contact.", nextMonth);
        if (await usage.GetTokensAsync(day, user) >= limits.UserTokensPerDay)
            return new("user-daily-tokens", "Ai atins limita zilnică de utilizare a asistentului. Te rugăm să revii mâine.", tomorrow);

        lock (_lock)
        {
            var minute = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerMinute);
            if (minute != _minute) { _minute = minute; _perMinute.Clear(); }
            if (today != _day) { _day = today; _perDay.Clear(); }
            var nextMinute = minute.AddMinutes(1) - now;

            if (_perDay.GetValueOrDefault(user) >= limits.UserRequestsPerDay)
                return new("user-daily-requests", "Ai atins numărul maxim de mesaje pentru azi. Te rugăm să revii mâine.", tomorrow);
            if (_perDay.GetValueOrDefault(Global) >= limits.GlobalRequestsPerDay)
                return new("global-daily-requests", "Asistentul a primit prea multe mesaje azi. Te rugăm să revii mâine.", tomorrow);
            if (_perMinute.GetValueOrDefault(user) >= limits.UserRequestsPerMinute)
                return new("user-minute-requests", "Trimiți mesaje prea repede. Așteaptă un minut și încearcă din nou.", nextMinute);
            if (_perMinute.GetValueOrDefault(Global) >= limits.GlobalRequestsPerMinute)
                return new("global-minute-requests", "Asistentul este foarte solicitat. Încearcă din nou peste un minut.", nextMinute);

            foreach (var key in new[] { user, Global })
            {
                _perMinute[key] = _perMinute.GetValueOrDefault(key) + 1;
                _perDay[key] = _perDay.GetValueOrDefault(key) + 1;
            }
        }
        return null;
    }

    public async Task RecordAsync(string user, long tokens)
    {
        if (tokens <= 0) return;
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var key in new[] { user, Global })
        {
            await usage.AddTokensAsync(Day(now), key, tokens);
            await usage.AddTokensAsync(Month(now), key, tokens);
        }
    }

    /// <summary>Sums the API-reported usage of model responses (one per tool round plus the final reply).</summary>
    public static (long Input, long Output) Usage(IEnumerable<ChatMessageContent> messages)
    {
        long input = 0, output = 0;
        foreach (var message in messages)
            if (message.Metadata?.GetValueOrDefault("Usage") is ChatTokenUsage u)
            {
                input += u.InputTokenCount;
                output += u.OutputTokenCount;
            }
        return (input, output);
    }

    /// <summary>The newest history messages that fit within both the message count and character limits.</summary>
    public static IEnumerable<ChatMessage> Trim(IEnumerable<ChatMessage>? history, AiLimits limits)
    {
        var chars = 0L;
        return (history ?? [])
            .Where(m => m?.Role is "user" or "assistant" && !string.IsNullOrEmpty(m.Content))
            .Reverse()
            .Take(limits.MaxHistoryMessages)
            .TakeWhile(m => (chars += m.Content.Length) <= limits.MaxHistoryChars)
            .Reverse()
            .ToList();
    }

    private static string Day(DateTime t) => t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Month(DateTime t) => t.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}

/// <summary>Stops the model from calling tools indefinitely, since every round is another billed completion.</summary>
public class ToolRoundLimit(IOptionsMonitor<AiLimits> options) : IAutoFunctionInvocationFilter
{
    public Task OnAutoFunctionInvocationAsync(AutoFunctionInvocationContext context, Func<AutoFunctionInvocationContext, Task> next)
    {
        if (context.RequestSequenceIndex < options.CurrentValue.MaxToolRounds) return next(context);
        context.Terminate = true;
        return Task.CompletedTask;
    }
}
