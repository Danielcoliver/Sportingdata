namespace SportingData.Infrastructure.Services;

internal static class SofaScoreRequestLimiter
{
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static DateTime lastRequestAtUtc = DateTime.MinValue;

    public static async Task WaitAsync(
        RapidApiOptions options,
        CancellationToken cancellationToken)
    {
        await RequestGate.WaitAsync(cancellationToken);
        try
        {
            var minimumInterval = TimeSpan.FromSeconds(
                (double)Math.Max(options.MinimumRequestIntervalSeconds, 0));
            var wait = minimumInterval - (DateTime.UtcNow - lastRequestAtUtc);
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken);
            }

            lastRequestAtUtc = DateTime.UtcNow;
        }
        finally
        {
            RequestGate.Release();
        }
    }
}
