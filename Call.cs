namespace SingleFlightCacheProject;

public class Call<TKey, TValue>
    where TKey : notnull
{
    private Task<TValue?>? _task;
    private readonly Lock _lock;

    public Call()
    {
        _lock = new Lock();
    }

    public async Task<TValue?> GetOrWaitAsync(
        Func<TKey, CancellationToken, Task<TValue?>> func,
        TKey key,
        CancellationToken ct
    )
    {
        Task<TValue?>? task;

        if (_task is null)
        {
            lock (_lock)
            {
                if (_task is null)
                    _task = DoWorkAsync(func, key, ct);
            }
        }

        task = _task;

        return await task.WaitAsync(ct).ConfigureAwait(false);
    }

    private async Task<TValue?> DoWorkAsync(
        Func<TKey, CancellationToken, Task<TValue?>> func,
        TKey key,
        CancellationToken ct
    )
    {
        return await func(key, ct);
    }
}
