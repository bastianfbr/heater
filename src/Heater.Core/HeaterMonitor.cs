using System.Net;

namespace Heater.Core;

/// <summary>
/// Trouve le chauffage puis suit son état. S'il se tait trop longtemps
/// (adresse changée, appareil débranché), la recherche recommence.
/// </summary>
public sealed partial class HeaterMonitor(Func<CancellationToken, Task<IPEndPoint?>> locate)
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
                while (!alive.IsCancellationRequested)
                    await FollowAsync(endPoint, publish, alive);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            finally { Detach(); }
        }
    }

    /// <summary>Un abonnement. Se termine aussi quand une commande demande à le refaire.</summary>
    private async Task FollowAsync(IPEndPoint endPoint, Action<HeaterState?> publish, CancellationTokenSource alive)
    {
        using var session = CancellationTokenSource.CreateLinkedTokenSource(alive.Token);
        Attach(endPoint, session);
        try
        {
            var client = new HeaterClient(endPoint) { SilenceTimeout = SilenceTimeout };
            await foreach (var state in client.WatchAsync(session.Token))
            {
                alive.CancelAfter(LostAfter);
                publish(state);
                Received?.Invoke(state);
            }
        }
        catch (OperationCanceledException) when (!alive.IsCancellationRequested) { }
        finally { Release(); }
    }

    private async Task<IPEndPoint?> TryLocateAsync(CancellationToken ct)
    {
        try { return await locate(ct); }
        catch (System.Net.Sockets.SocketException) { return null; }
    }
}
