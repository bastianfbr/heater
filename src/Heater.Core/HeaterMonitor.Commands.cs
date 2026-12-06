using System.Net;

namespace Heater.Core;

public enum CommandOutcome
{
    /// <summary>L'état annoncé par l'appareil reflète la commande.</summary>
    Confirmed,
    /// <summary>Acceptée, mais aucun état ne la reflète.</summary>
    Unconfirmed,
    /// <summary>Pas de réponse « success ».</summary>
    Failed,
    /// <summary>Aucun chauffage suivi en ce moment.</summary>
    Unavailable,
    /// <summary>Une autre commande est en cours ; rien n'est mis en file.</summary>
    Busy,
}

public sealed partial class HeaterMonitor
{
    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _sending = new(1, 1);
    private IPEndPoint? _endPoint;
    private CancellationTokenSource? _session;
    private event Action<HeaterState>? Received;

    public TimeSpan ReplyTimeout { get; init; } = TimeSpan.FromSeconds(3);
    /// <summary>Attente d'un état reflétant la commande, avant puis après réabonnement.</summary>
    public TimeSpan ConfirmTimeout { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>Envoie une commande au chauffage suivi et attend que son état la reflète.</summary>
    public async Task<CommandOutcome> SendAsync(HeaterCommand command, CancellationToken ct = default)
    {
        if (!await _sending.WaitAsync(0, ct)) return CommandOutcome.Busy;
        var applied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var heard = false;
        void Watch(HeaterState state)
        {
            heard = true;
            if (command.IsAppliedBy(state)) applied.TrySetResult();
        }

        try
        {
            IPEndPoint? target;
            lock (_gate) target = _endPoint;
            if (target is null) return CommandOutcome.Unavailable;

            Received += Watch; // avant l'envoi : l'appareil peut annoncer le changement aussitôt
            if (!await new HeaterControl(target) { ReplyTimeout = ReplyTimeout }.SendAsync(command, ct))
                return CommandOutcome.Failed;

            heard = false;
            if (await WaitAsync(applied.Task, ct)) return CommandOutcome.Confirmed;
            // Silence complet : la commande a pu couper l'abonnement.
            if (!heard) Resubscribe();
            return await WaitAsync(applied.Task, ct) ? CommandOutcome.Confirmed : CommandOutcome.Unconfirmed;
        }
        finally
        {
            Received -= Watch;
            _sending.Release();
        }
    }

    private async Task<bool> WaitAsync(Task task, CancellationToken ct)
    {
        try
        {
            await task.WaitAsync(ConfirmTimeout, ct);
            return true;
        }
        catch (TimeoutException) { return false; }
    }

    private void Attach(IPEndPoint endPoint, CancellationTokenSource session)
    {
        lock (_gate) (_endPoint, _session) = (endPoint, session);
    }

    private void Release()
    {
        lock (_gate) _session = null;
    }

    private void Detach()
    {
        lock (_gate) (_endPoint, _session) = (null, null);
    }

    private void Resubscribe()
    {
        // CancelAsync : les suites ne doivent pas s'exécuter sous le verrou.
        lock (_gate) _ = _session?.CancelAsync();
    }
}
