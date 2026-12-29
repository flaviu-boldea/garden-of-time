# Grădina Timpului

Static Romanian-language website for Grădina Timpului, a nature retreat in Buzaiel, Vama Buzăului.

The site lives in `src/GardenOfTime.Web/wwwroot` (multi-page: `index.html`, `gradina.html`, `experiente.html`, `tarife.html`, `cum-ajungi.html`, `contact.html`, plus `styles.css` and `script.js`, which also provides the floating chat widget) and is served by the .NET app; `chat.html` is a standalone chatbot test page. The page is built with plain HTML, CSS, and JavaScript; its editorial photographs and typefaces load from external services.

## Chat AI usage limits

`/api/chat` is the only place the app calls the AI model (Azure OpenAI). It is protected by the settings below, set as environment variables / Azure App Settings (`AiLimits__Name`) or in an `AiLimits` section of `appsettings.json` (changes to the file apply without a restart). There is no admin UI. A limit of `0` blocks all requests (for the `Max...` caps, keep a positive value).

| Setting | Default | Meaning |
| --- | --- | --- |
| `AiLimits__Enabled` | `false` | Kill switch: `false` turns the assistant off (503) |
| `AiLimits__UserRequestsPerMinute` / `PerDay` | 10 / 100 | Requests per user |
| `AiLimits__GlobalRequestsPerMinute` / `PerDay` | 60 / 1000 | Requests for all users |
| `AiLimits__UserTokensPerDay` / `PerMonth` | 100000 / 1000000 | Token budget per user (input + output) |
| `AiLimits__GlobalTokensPerDay` / `PerMonth` | 1000000 / 10000000 | Token budget for all users |
| `AiLimits__MaxInputChars` | 2000 | Longest accepted message |
| `AiLimits__MaxHistoryMessages` / `AiLimits__MaxHistoryChars` | 10 / 8000 | Conversation history sent to the model |
| `AiLimits__MaxOutputTokens` | 800 | `max_tokens` of each model call |
| `AiLimits__MaxToolRounds` | 5 | Tool-calling rounds per message |

- Exceeding a rate limit or budget returns 429 with a message shown in the chat, and a `Retry-After` header. Days and months are UTC.
- Token counts come from the API's usage data, including every tool round. Usage is known only after a call, so requests already in progress can slightly overshoot a budget.
- Budgets are stored in the `aiusage` table when `Storage__ConnectionString` is set; otherwise they are in memory and reset on restart. Request rates are always in memory, per app instance.
- After configuring Azure Table Storage, set `AiLimits__Enabled=true` to enable the assistant. An explicit setting overrides the default even when storage is not configured.
- A "user" is a hash of the client IP address (IPv6 /64), so people sharing a network share limits. If the app runs behind a reverse proxy (for example App Service on Linux or a container), set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, or everyone counts as one user. Do not set it if clients connect directly, since they could fake their address.
- Each request logs the user hash and input/output tokens (category `Chat`); rejections are logged as warnings.
