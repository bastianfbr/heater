using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Heater.Core;
using Heater.Simulator;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };

try
{
    switch (args)
    {
        case ["discover"]:
            var found = await HeaterClient.DiscoverAsync(BroadcastTargets(), TimeSpan.FromSeconds(4), stop.Token);
            foreach (var h in found) Console.WriteLine($"{h.EndPoint.Address}  {h.Info.Name}  {h.Info.Model}");
            if (found.Count == 0) Console.WriteLine("Aucun chauffage trouvé.");
            break;
        case ["watch", var host, .. var rest]:
            var seconds = rest is [var s] ? int.Parse(s) : 0;
            if (seconds > 0) stop.CancelAfter(TimeSpan.FromSeconds(seconds));
            await WatchAsync(new IPEndPoint(IPAddress.Parse(host), HeaterClient.DefaultPort));
            break;
        case ["demo"]:
            await using (var fake = new FakeHeater(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromSeconds(1)))
                await WatchAsync(fake.EndPoint);
            break;
        default:
            Console.WriteLine("Usage : discover | watch <ip> [secondes] | demo");
            return 1;
    }
}
catch (OperationCanceledException) { }
return 0;

async Task WatchAsync(IPEndPoint endPoint)
{
    HeaterState? last = null;
    await foreach (var s in new HeaterClient(endPoint).WatchAsync(stop.Token))
    {
        // Le RSSI bouge en permanence : on ne réaffiche pas pour lui seul.
        if (last is not null && s with { Rssi = 0 } == last with { Rssi = 0 }) continue;
        last = s;
        Console.WriteLine($"{DateTime.Now:HH:mm:ss}  {s.Name}  {(s.IsOn ? "allumé" : "éteint")}  mode {s.Mode}  chauffe {s.Activity}  " +
            $"pièce {s.RoomTemperature:0.0} °C  consigne {s.TargetTemperature} °C  oscillation {(s.Oscillating ? "oui" : "non")}  " +
            $"verrou {(s.ChildLock ? "oui" : "non")}  bip {(s.Beep ? "oui" : "non")}  erreur {s.ErrorCode}");
    }
}

static IEnumerable<IPEndPoint> BroadcastTargets() =>
    NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses)
        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
        .Select(a =>
        {
            var ip = a.Address.GetAddressBytes();
            var mask = a.IPv4Mask.GetAddressBytes();
            return new IPEndPoint(new IPAddress(ip.Select((b, i) => (byte)(b | ~mask[i])).ToArray()), HeaterClient.DefaultPort);
        });
