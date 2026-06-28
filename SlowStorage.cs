using System.Collections.Concurrent;

namespace SingleFlightCacheProject;

public sealed class SlowStorage<TKey, TValue>
    where TKey : notnull
{
    private ConcurrentDictionary<TKey, TValue> _storage;
    private const int msDelayMax = 400;
    private const int msDelayMin = 1000;

    public SlowStorage()
    {
        _storage = new ConcurrentDictionary<TKey, TValue>();
    }

    public async Task<TValue?> GetAsync(TKey key)
    {
        await Task.Delay(GetDelay());

        return _storage.TryGetValue(key, out var val) ? val : default;
    }

    public async Task InsertAsync(TKey key, TValue value)
    {
        _storage[key] = value;
    }

    private int GetDelay()
    {
        var rand = new Random();
        return msDelayMax + rand.Next(msDelayMax);
    }
}
