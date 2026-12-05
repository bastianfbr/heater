using System.Net;
using Heater.Core;
using Heater.Simulator;

/// <summary>Tests des commandes, uniquement contre le simulateur.</summary>
internal static class CommandTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(300);

    private static FakeHeater Fake(int intervalMs = 50) =>
        new(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromMilliseconds(intervalMs));

    public static async Task RunAsync(Action<string, bool> check)
    {
        check("commande au format de la source", HeaterCommand.Oscillation(true).ToJson()
            == """{"state":{"desired":{"CommandType":"app","DeviceId":"","EnduserId":"","D0320F":45}}}""");
        check("refuse une valeur hors limites", Throws(() => HeaterCommand.Target(0)) && Throws(() => HeaterCommand.Target(38))
            && Throws(() => HeaterCommand.Mode(HeaterMode.Standby)) && Throws(() => HeaterCommand.Mode(HeaterMode.Unknown)));

        await using (var fake = Fake())
        {
            await WithMonitor(fake, async monitor =>
            {
                (string, HeaterCommand)[] commands =
                [
                    ("oscillation", HeaterCommand.Oscillation(false)), ("consigne", HeaterCommand.Target(24)),
                    ("mode", HeaterCommand.Mode(HeaterMode.Ventilation)), ("arrêt", HeaterCommand.Power(false)),
                    ("marche", HeaterCommand.Power(true)),
                ];
                foreach (var (name, command) in commands)
                    check($"commande confirmée : {name}", await monitor.SendAsync(command) == CommandOutcome.Confirmed);
            });
            check("une trame par commande", fake.Commands.Count == 5);
        }

        await using (var fake = Fake())
        {
            fake.RefuseControls = 1;
            var ok = await new HeaterControl(fake.EndPoint).SendAsync(HeaterCommand.Target(22));
            check("un refus, puis un seul nouvel essai", ok && fake.Commands.Count == 2);
            fake.RefuseControls = 5;
            ok = await new HeaterControl(fake.EndPoint).SendAsync(HeaterCommand.Target(23));
            check("abandonne après deux refus", !ok && fake.Commands.Count == 4);
        }

        await using (var fake = Fake())
        {
            fake.IgnoreControls = true;
            var ok = await new HeaterControl(fake.EndPoint) { ReplyTimeout = Short }.SendAsync(HeaterCommand.Power(false));
            check("échoue sans réponse", !ok && fake.Commands.Count == 2);
        }

        await using (var fake = Fake())
        {
            fake.AcceptWithoutApplying = true;
            await WithMonitor(fake, async monitor => check("signale une commande sans effet",
                await monitor.SendAsync(HeaterCommand.Target(30)) == CommandOutcome.Unconfirmed));
        }

        await using (var fake = Fake(100))
        {
            fake.SyncDropsSubscription = true;
            await WithMonitor(fake, async monitor => check("refait l'abonnement coupé par une commande",
                await monitor.SendAsync(HeaterCommand.Target(25)) == CommandOutcome.Confirmed));
        }

        check("rien à commander sans chauffage",
            await new HeaterMonitor(_ => Task.FromResult<IPEndPoint?>(null)).SendAsync(HeaterCommand.Power(true)) == CommandOutcome.Unavailable);
    }

    /// <summary>Lance le suivi, attend le premier état, exécute puis arrête.</summary>
    private static async Task WithMonitor(FakeHeater fake, Func<HeaterMonitor, Task> body)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var monitor = new HeaterMonitor(_ => Task.FromResult<IPEndPoint?>(fake.EndPoint))
        {
            ReplyTimeout = Short,
            ConfirmTimeout = TimeSpan.FromMilliseconds(800),
        };
        var running = monitor.RunAsync(s => { if (s is not null) first.TrySetResult(); }, stop.Token);
        await first.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await body(monitor);
        stop.Cancel();
        try { await running; }
        catch (OperationCanceledException) { }
    }

    private static bool Throws(Action action)
    {
        try { action(); }
        catch (ArgumentOutOfRangeException) { return true; }
        return false;
    }
}
