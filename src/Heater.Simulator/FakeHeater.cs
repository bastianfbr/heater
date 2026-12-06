using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Heater.Core;

namespace Heater.Simulator;

/// <summary>Faux CX3120 : répond à info, sync, abonnement d'état et commandes.</summary>
public sealed partial class FakeHeater : IAsyncDisposable
{
    private readonly UdpClient _udp;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private CancellationTokenSource? _subscription;

    public IPEndPoint EndPoint { get; }
    public TimeSpan Interval { get; }
    /// <summary>Insère un message corrompu avant le premier état, comme observé sur le vrai appareil.</summary>
    public bool SendGarbageFirst { get; }

    public FakeHeater(IPEndPoint listen, TimeSpan interval, bool sendGarbageFirst = false)
    {
        _udp = new UdpClient(listen);
        EndPoint = (IPEndPoint)_udp.Client.LocalEndPoint!;
        Interval = interval;
        SendGarbageFirst = sendGarbageFirst;
        _loop = RunAsync(_stop.Token);
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            while (true)
            {
                var datagram = await _udp.ReceiveAsync(ct);
                if (CoapMessage.Decode(datagram.Buffer) is not { } request) continue;
                switch (request.Code, request.Path)
                {
                    case (CoapMessage.Get, "/sys/dev/info"):
                        await ReplyAsync(request, datagram.RemoteEndPoint,
                            """{"name":"Simulateur","modelid":"CX3120/01","device_id":"simulateur"}""", ct);
                        break;
                    case (CoapMessage.Post, "/sys/dev/sync"):
                        if (SyncDropsSubscription) _subscription?.Cancel();
                        await ReplyAsync(request, datagram.RemoteEndPoint, "00000001", ct);
                        break;
                    case (CoapMessage.Post, "/sys/dev/control"):
                        if (Apply(request.Payload) is { } answer) await ReplyAsync(request, datagram.RemoteEndPoint, answer, ct);
                        break;
                    case (CoapMessage.Get, "/sys/dev/status"):
                        _subscription?.Cancel();
                        _subscription = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        _ = NotifyAsync(request, datagram.RemoteEndPoint, _subscription.Token);
                        break;
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task NotifyAsync(CoapMessage request, IPEndPoint client, CancellationToken ct)
    {
        try
        {
            if (SendGarbageFirst) await ReplyAsync(request, client, new string('Z', 200), ct);
            for (uint n = 1; ; n++)
            {
                var frame = PhilipsCrypto.Encrypt(n.ToString("X8"), StateJson(187 + (int)(n % 4), Snapshot()));
                await ReplyAsync(request, client, frame, ct);
                await Task.Delay(Interval, ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    public static string StateJson(int temperature, IReadOnlyDictionary<string, int>? changes = null)
    {
        var reported = new Dictionary<string, object>
        {
            ["D01S03"] = "Simulateur", ["D01S05"] = "CX3120/01", ["D01S12"] = "0.3.9", ["rssi"] = -30,
            ["D03102"] = 1, ["D03103"] = 0, ["D0310A"] = 3, ["D0310C"] = 66, ["D0310E"] = 20,
            ["D0320F"] = 45, ["D03110"] = 0, ["D03211"] = 0, ["D03224"] = temperature,
            ["D03130"] = 100, ["D0313F"] = 66, ["D03240"] = 0,
        };
        foreach (var (key, value) in changes ?? new Dictionary<string, int>()) reported[key] = value;
        return JsonSerializer.Serialize(new { state = new { reported } });
    }

    private async Task ReplyAsync(CoapMessage request, IPEndPoint client, string payload, CancellationToken ct)
    {
        var reply = new CoapMessage(CoapType.NonConfirmable, CoapMessage.Content, request.MessageId, request.Token)
        {
            Payload = Encoding.UTF8.GetBytes(payload),
        };
        await _udp.SendAsync(reply.Encode(), client, ct);
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _loop;
        _udp.Dispose();
    }
}
