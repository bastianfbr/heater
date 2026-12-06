using System.Net;
using Heater.Core;
using Heater.Simulator;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace Heater.App;

public partial class App : Application
{
    private readonly CancellationTokenSource _stop = new();
    private FlyoutWindow? _flyout;
    private TrayIcon? _tray;
    private FakeHeater? _fake;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // --demo : faux chauffage sur la boucle locale.
        if (Environment.GetCommandLineArgs().Contains("--demo"))
            _fake = new FakeHeater(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromSeconds(2));

        var monitor = new HeaterMonitor(LocateAsync);
        // Les commandes essayées sur l'appareil sont actives (D-009). --lecture-seule les retire.
        Func<HeaterCommand, Task<CommandOutcome>>? send = Environment.GetCommandLineArgs().Contains("--lecture-seule")
            ? null
            : command => Task.Run(() => monitor.SendAsync(command, _stop.Token));
        _flyout = new FlyoutWindow(send);
        _tray = new TrayIcon(_flyout.Toggle, QuitAsync);
        var ui = DispatcherQueue.GetForCurrentThread();
        _ = Task.Run(() => monitor.RunAsync(state => ui.TryEnqueue(() =>
        {
            _flyout.Show(state);
            _tray?.Show(state);
        }), _stop.Token));
        if (_fake is not null) _flyout.Toggle();
    }

    private async Task<IPEndPoint?> LocateAsync(CancellationToken ct)
    {
        if (_fake is not null) return _fake.EndPoint;
        var found = await HeaterClient.DiscoverAsync(NetworkTargets.Broadcast(), TimeSpan.FromSeconds(4), ct);
        return found.Count > 0 ? found[0].EndPoint : null;
    }

    private async void QuitAsync()
    {
        _stop.Cancel();
        _tray?.Dispose();
        _tray = null;
        if (_fake is not null) await _fake.DisposeAsync();
        Exit();
    }
}
