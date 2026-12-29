# GOT-006: Chat AI usage limits

Status: draft

## Intent
The chat assistant cannot be abused or run up unbounded AI costs.

## Acceptance criteria
1. **GOT-006.1** Requests are rate limited per user and globally, per minute and per day.
2. **GOT-006.2** API-reported token usage, including tool rounds, counts against per-user and global daily and monthly budgets; once a budget is exhausted the visitor gets a clear message.
3. **GOT-006.3** Message length, conversation history, output tokens and tool rounds are capped per request.
4. **GOT-006.4** Limits are configurable, and a kill switch turns the assistant off without calling the AI service.
5. **GOT-006.5** AI usage and rejected requests are logged without the visitor's address.
