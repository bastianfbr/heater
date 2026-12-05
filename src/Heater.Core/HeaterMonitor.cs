using System.Net;

namespace Heater.Core;

/// <summary>
/// Trouve le chauffage puis suit son état. S'il se tait trop longtemps
/// (adresse changée, appareil débranché), la recherche recommence.
/// </summary>
public sealed class HeaterMonitor(Func<CancellationToken, Task<IPEndPoint?>> locate)
{
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(5);
    public TimeSpan LostAfter { get; init; } = TimeSpan.FromMinutes(3);
    public TimeSpan SilenceTimeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Un état à chaque notification ; null quand le chauffage est recherché.</summary>
    public async Task RunAsync(Action<HeaterState?> publish, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            publish(null);
            var endPoint = await TryLocateAsync(ct);
            if (endPoint is null)
            {
                await Task.Delay(RetryDelay, ct);
                continue;
            }

            using var alive = CancellationTokenSource.CreateLinkedTokenSource(ct);
            alive.CancelAfter(LostAfter);
            try
            {
                var client = new HeaterClient(endPoint) { SilenceTimeout = SilenceTimeout };
                await foreach (var state in client.WatchAsync(alive.Token))
                {
                    alive.CancelAfter(LostAfter);
                    publish(state);
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
        }
    }

    private async Task<IPEndPoint?> TryLocateAsync(CancellationToken ct)
    {
        try { return await locate(ct); }
        catch (System.Net.Sockets.SocketException) { return null; }
    }
}
