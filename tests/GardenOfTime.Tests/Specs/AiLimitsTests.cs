using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GardenOfTime.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GardenOfTime.Tests.Specs;

public class AiLimitsTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Monitor(AiLimits value) : IOptionsMonitor<AiLimits>
    {
        public AiLimits CurrentValue => value;
        public AiLimits Get(string? name) => value;
        public IDisposable? OnChange(Action<AiLimits, string?> listener) => null;
    }

    /// <summary>Stands in for Azure OpenAI: each call returns 100 input and 20 output tokens.</summary>
    private sealed class FakeModel(int toolRounds) : HttpMessageHandler
    {
        public readonly List<string> Requests = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(await request.Content!.ReadAsStringAsync(ct));
            object message = Requests.Count <= toolRounds
                ? new { role = "assistant", tool_calls = new[] { new { id = $"c{Requests.Count}", type = "function", function = new { name = "Garden-GetAreaInfo", arguments = "{}" } } } }
                : new { role = "assistant", content = "Salut" };
            var body = JsonSerializer.Serialize(new
            {
                id = "1", @object = "chat.completion", created = 0, model = "m",
                choices = new[] { new { index = 0, finish_reason = Requests.Count <= toolRounds ? "tool_calls" : "stop", message } },
                usage = new { prompt_tokens = 100, completion_tokens = 20, total_tokens = 120 },
            });
            return new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class Logs : ILoggerProvider, ILogger
    {
        public readonly List<string> Lines = [];
        public ILogger CreateLogger(string category) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? e, Func<TState, Exception?, string> format)
        {
            lock (Lines) Lines.Add(format(state, e));
        }
        public void Dispose() { }
    }

    private static WebApplicationFactory<Program> App(FakeModel model, Logs? logs = null, params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("AzureOpenAI:Endpoint", "https://fake.openai.azure.com/");
            b.UseSetting("AzureOpenAI:ApiKey", "fake");
            b.UseSetting("Storage:ConnectionString", "");
            foreach (var (key, value) in settings) b.UseSetting(key, value);
            b.ConfigureTestServices(s => s.AddSingleton(new HttpClient(model)));
            if (logs is not null) b.ConfigureLogging(l => l.AddProvider(logs));
        });

    private static Task<HttpResponseMessage> Chat(HttpClient client, string message = "Salut", object? history = null) =>
        client.PostAsJsonAsync("/api/chat", new { message, history });

    private static async Task<string> Text(HttpResponseMessage response, string property) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty(property).GetString()!;

    private static AiGuard Guard(AiLimits limits, Clock clock) => new(new Monitor(limits), new InMemoryUsageStore(), clock);

    [Theory]
    [Spec("GOT-006.1")]
    [InlineData(1, 9, 9, 9, "user-minute-requests", false)]
    [InlineData(9, 1, 9, 9, "user-daily-requests", false)]
    [InlineData(9, 9, 1, 9, "global-minute-requests", true)]
    [InlineData(9, 9, 9, 1, "global-daily-requests", true)]
    public async Task Limits_request_rates(int userMinute, int userDay, int globalMinute, int globalDay, string reason, bool blocksOthers)
    {
        var clock = new Clock();
        var guard = Guard(new()
        {
            UserRequestsPerMinute = userMinute, UserRequestsPerDay = userDay,
            GlobalRequestsPerMinute = globalMinute, GlobalRequestsPerDay = globalDay,
        }, clock);

        Assert.Null(await guard.TryAcquireAsync("a"));
        Assert.Equal(reason, (await guard.TryAcquireAsync("a"))?.Reason);
        Assert.Equal(blocksOthers, await guard.TryAcquireAsync("b") is not null);

        clock.Now = clock.Now.AddDays(1);
        Assert.Null(await guard.TryAcquireAsync("a"));
    }

    [Theory]
    [Spec("GOT-006.2")]
    [InlineData(100, 999, 999, 999, "user-daily-tokens", false, false)]
    [InlineData(999, 100, 999, 999, "user-monthly-tokens", false, true)]
    [InlineData(999, 999, 100, 999, "global-daily-tokens", true, false)]
    [InlineData(999, 999, 999, 100, "global-monthly-tokens", true, true)]
    public async Task Limits_token_budgets(long userDay, long userMonth, long globalDay, long globalMonth,
        string reason, bool blocksOthers, bool monthly)
    {
        var clock = new Clock();
        var guard = Guard(new()
        {
            UserTokensPerDay = userDay, UserTokensPerMonth = userMonth,
            GlobalTokensPerDay = globalDay, GlobalTokensPerMonth = globalMonth,
        }, clock);

        await guard.RecordAsync("a", 100);
        Assert.Equal(reason, (await guard.TryAcquireAsync("a"))?.Reason);
        Assert.Equal(blocksOthers, await guard.TryAcquireAsync("b") is not null);

        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(monthly, await guard.TryAcquireAsync("a") is not null);
        clock.Now = clock.Now.AddMonths(1);
        Assert.Null(await guard.TryAcquireAsync("a"));
    }

    [Fact]
    [Spec("GOT-006.2")]
    [Spec("GOT-006.5")]
    public async Task Counts_usage_of_every_tool_round_then_reports_the_exhausted_budget()
    {
        var model = new FakeModel(toolRounds: 1);
        var logs = new Logs();
        await using var app = App(model, logs, ("AiLimits:Enabled", "true"), ("AiLimits:UserTokensPerDay", "240"));
        var client = app.CreateClient();

        var first = await Chat(client);
        Assert.Equal("Salut", await Text(first, "reply"));
        var second = await Chat(client);

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Contains("limita zilnică", await Text(second, "error"));
        Assert.NotNull(second.Headers.RetryAfter);
        Assert.Equal(2, model.Requests.Count);
        Assert.Contains(logs.Lines, l => l.Contains("200 input, 40 output"));
        Assert.Contains(logs.Lines, l => l.Contains("user-daily-tokens"));
    }

    [Fact]
    [Spec("GOT-006.3")]
    public async Task Caps_input_history_and_output_tokens()
    {
        var model = new FakeModel(toolRounds: 0);
        await using var app = App(model, null,
            ("AiLimits:Enabled", "true"), ("AiLimits:MaxInputChars", "10"), ("AiLimits:MaxHistoryMessages", "2"), ("AiLimits:MaxOutputTokens", "123"));
        var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await Chat(client, new string('x', 11))).StatusCode);
        Assert.Empty(model.Requests);

        var history = new[] { "first", "second", "third" }.Select(c => new { role = "user", content = c });
        Assert.Equal(HttpStatusCode.OK, (await Chat(client, history: history)).StatusCode);
        var sent = Assert.Single(model.Requests);
        Assert.DoesNotContain("\"first\"", sent);
        Assert.Contains("\"second\"", sent);
        Assert.Contains("\"third\"", sent);
        Assert.Matches("\"max(_completion)?_tokens\":123", sent);
    }

    [Fact]
    [Spec("GOT-006.3")]
    public void Drops_oldest_history_beyond_the_character_limit()
    {
        ChatMessage[] history = [new("user", "aaaa"), new("assistant", "bbbb"), new("system", "no"), new("user", "cccc")];

        var kept = AiGuard.Trim(history, new() { MaxHistoryChars = 8 });

        Assert.Equal(["bbbb", "cccc"], kept.Select(m => m.Content));
    }

    [Fact]
    [Spec("GOT-006.3")]
    public async Task Stops_a_model_that_keeps_calling_tools()
    {
        var model = new FakeModel(toolRounds: 100);
        await using var app = App(model, null, ("AiLimits:Enabled", "true"), ("AiLimits:MaxToolRounds", "2"));

        var response = await Chat(app.CreateClient());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("reformulează", await Text(response, "reply"));
        Assert.Equal(3, model.Requests.Count);
    }

    [Fact]
    [Spec("GOT-006.4")]
    public async Task Assistant_is_disabled_by_default()
    {
        var model = new FakeModel(toolRounds: 0);
        await using var app = App(model);

        var response = await Chat(app.CreateClient());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(model.Requests);
    }

    [Fact]
    [Spec("GOT-006.4")]
    public async Task Kill_switch_disables_the_assistant()
    {
        var model = new FakeModel(toolRounds: 0);
        await using var app = App(model, null, ("AiLimits:Enabled", "false"));

        var response = await Chat(app.CreateClient());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(model.Requests);
    }

    [Fact]
    [Spec("GOT-006.1")]
    public void Identifies_users_by_address_without_storing_it()
    {
        static string Id(string ip) => AiGuard.UserId(IPAddress.Parse(ip));

        Assert.DoesNotContain("203.0.113.7", Id("203.0.113.7"));
        Assert.NotEqual(Id("203.0.113.7"), Id("203.0.113.8"));
        Assert.Equal(Id("203.0.113.7"), Id("::ffff:203.0.113.7"));
        Assert.Equal(Id("2001:db8:1:2::1"), Id("2001:db8:1:2:ffff::9"));
    }
}
