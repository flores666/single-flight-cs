namespace SingleFlightCacheProject;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var sfCache = new SingleFlightCache<string, string>();
        var slowStorage = new SlowStorage<string, string>();

        await sfCache.GetOrLoadAsync(
            "1",
            (key, ct) =>
            {
                return Task.FromResult(key.ToString());
            },
            CancellationToken.None
        );

        await sfCache.GetOrLoadAsync(
            "2",
            (key, ct) =>
            {
                return Task.FromResult(key.ToString());
            },
            CancellationToken.None
        );

        await slowStorage.InsertAsync("3", "3");

        var tasks = new List<ValueTask<string?>>();

        for (var i = 0; i < 100; i++)
        {
            var idx = i;
            new Thread(async () =>
            {
                var key = "3";
                var val = await sfCache.GetOrLoadAsync(
                    key,
                    async (key, ct) =>
                    {
                        return await slowStorage.GetAsync(key) ?? "Not Found";
                    },
                    CancellationToken.None
                );

                Console.WriteLine("THREAD {0}, VALUE {1} INDEX {2}", idx + 1, val, key);
            }).Start();
        }

        Thread.Sleep(4000);
    }
}
