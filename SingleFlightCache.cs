using System.Collections.Concurrent;

namespace SingleFlightCacheProject;

public sealed class SingleFlightCache<TKey, TValue>
    where TKey : notnull
{
    private readonly Lock _lock;
    private readonly ConcurrentDictionary<TKey, TValue> _cache;
    private readonly ConcurrentDictionary<TKey, Call<TKey, TValue>> _calls;

    public SingleFlightCache()
    {
        _lock = new Lock();
        _cache = new ConcurrentDictionary<TKey, TValue>();
        _calls = new ConcurrentDictionary<TKey, Call<TKey, TValue>>();
    }

    public async ValueTask<TValue?> GetOrLoadAsync(
        TKey key,
        Func<TKey, CancellationToken, Task<TValue?>> loader,
        CancellationToken ct
    )
    {
        if (_cache.TryGetValue(key, out var val))
        {
            return val;
        }

        var (call, found) = GetCall(key);
        if (!found)
        {
            try
            {
                val = await call.GetOrWaitAsync(loader, key, ct);
                if (val is not null)
                    _cache[key] = val;
            }
            finally
            {
                RemoveCall(key, call);
            }

            return val;
        }

        val = await call.GetOrWaitAsync(loader, key, ct).ConfigureAwait(false);

        return val;
    }

    private void RemoveCall(TKey key, Call<TKey, TValue> call)
    {
        lock (_lock)
        {
            if (_calls.TryGetValue(key, out var val) && ReferenceEquals(call, val))
            {
                _calls.TryRemove(key, out _);
            }
        }
    }

    private (Call<TKey, TValue>, bool) GetCall(TKey key)
    {
        lock (_lock)
        {
            if (_calls.TryGetValue(key, out var val))
            {
                return (val, true);
            }

            var call = new Call<TKey, TValue>();
            _calls[key] = call;

            return (call, false);
        }
    }
}
