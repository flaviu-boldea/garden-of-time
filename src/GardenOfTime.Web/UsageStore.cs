using System.Collections.Concurrent;
using Azure.Data.Tables;

namespace GardenOfTime.Web;

/// <summary>Token counters per period ("yyyy-MM-dd" or "yyyy-MM") and key (user or global).</summary>
public interface IUsageStore
{
    Task<long> GetTokensAsync(string period, string key);
    Task AddTokensAsync(string period, string key, long tokens);
}

public class InMemoryUsageStore : IUsageStore
{
    private readonly ConcurrentDictionary<(string Period, string Key), long> _tokens = new();

    public Task<long> GetTokensAsync(string period, string key) => Task.FromResult(_tokens.GetValueOrDefault((period, key)));

    public Task AddTokensAsync(string period, string key, long tokens)
    {
        // Drop counters of earlier days/months.
        foreach (var old in _tokens.Keys.Where(k => k.Period.Length == period.Length && string.CompareOrdinal(k.Period, period) < 0))
            _tokens.TryRemove(old, out _);
        _tokens.AddOrUpdate((period, key), tokens, (_, total) => total + tokens);
        return Task.CompletedTask;
    }
}

/// <summary>Azure Table Storage counters (PartitionKey = period, RowKey = key), so budgets survive restarts.</summary>
public class TableUsageStore(TableClient table) : IUsageStore
{
    private const int Attempts = 10;
    private bool _created;

    private async Task EnsureAsync()
    {
        if (_created) return;
        await table.CreateIfNotExistsAsync();
        _created = true;
    }

    public async Task<long> GetTokensAsync(string period, string key)
    {
        await EnsureAsync();
        var r = await table.GetEntityIfExistsAsync<TableEntity>(period, key);
        return r.HasValue ? r.Value!.GetInt64("Tokens") ?? 0 : 0;
    }

    public async Task AddTokensAsync(string period, string key, long tokens)
    {
        await EnsureAsync();
        for (var attempt = 1; ; attempt++)
        {
            var r = await table.GetEntityIfExistsAsync<TableEntity>(period, key);
            try
            {
                if (!r.HasValue)
                    await table.AddEntityAsync(new TableEntity(period, key) { ["Tokens"] = tokens });
                else
                {
                    var entity = r.Value!;
                    entity["Tokens"] = (entity.GetInt64("Tokens") ?? 0) + tokens;
                    await table.UpdateEntityAsync(entity, entity.ETag);
                }
                return;
            }
            // Another request wrote the counter first: read it again.
            catch (Azure.RequestFailedException e) when (e.Status is 409 or 412 && attempt < Attempts) { }
        }
    }
}
