using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Heater.Core;

public sealed record DiscoveredHeater(IPEndPoint EndPoint, HeaterInfo Info);

/// <summary>Découverte et suivi de l'état. Il ne modifie rien : voir <see cref="HeaterControl"/>.</summary>
public sealed class HeaterClient(IPEndPoint endPoint)
{
    public const int DefaultPort = 5683;
    private const string InfoPath = "/sys/dev/info", StatusPath = "/sys/dev/status";

    public TimeSpan ReplyTimeout { get; init; } = TimeSpan.FromSeconds(3);
    /// <summary>Sans notification pendant ce délai, l'abonnement est refait.</summary>
    public TimeSpan SilenceTimeout { get; init; } = TimeSpan.FromSeconds(60);

    public static async Task<IReadOnlyList<DiscoveredHeater>> DiscoverAsync(
        IEnumerable<IPEndPoint> targets, TimeSpan duration, CancellationToken ct = default)
    {
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        var request = CoapExchange.Request(CoapType.NonConfirmable, CoapMessage.Get, InfoPath);
        foreach (var target in targets)
        {
            try { await udp.SendAsync(request.Encode(), target, ct); }
            catch (SocketException) { /* interface sans broadcast */ }
        }

        var found = new Dictionary<string, DiscoveredHeater>();
        using var window = CancellationTokenSource.CreateLinkedTokenSource(ct);
        window.CancelAfter(duration);
        try
        {
            while (true)
            {
                var datagram = await udp.ReceiveAsync(window.Token);
                var reply = CoapMessage.Decode(datagram.Buffer);
                if (reply is null || !reply.Token.SequenceEqual(request.Token)) continue;
                if (ParseInfo(reply.Payload) is { } info)
                    found[info.DeviceId] = new DiscoveredHeater(datagram.RemoteEndPoint, info);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
        return [.. found.Values];
    }

    /// <summary>
    /// Suit l'état jusqu'à annulation. Les messages illisibles sont ignorés ;
    /// après un silence ou une erreur réseau, la session est rouverte.
    /// </summary>
    public async IAsyncEnumerable<HeaterState> WatchAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            using var udp = new UdpClient(endPoint.AddressFamily);
            udp.Connect(endPoint);
            CoapMessage? subscription = null;
            try
            {
                if (await CoapExchange.SyncAsync(udp, ReplyTimeout, ct) is not null)
                {
                    subscription = CoapExchange.Request(CoapType.Confirmable, CoapMessage.Get, StatusPath, observe: true);
                    await udp.SendAsync(subscription.Encode(), ct);
                }
            }
            catch (SocketException) { subscription = null; }

            while (subscription is not null)
            {
                CoapMessage? message;
                try { message = await CoapExchange.ReceiveAsync(udp, subscription.Token, SilenceTimeout, ct); }
                catch (SocketException) { break; }
                if (message is null) break;
                if (message.Code != CoapMessage.Content) continue;
                if (PhilipsCrypto.TryDecrypt(Encoding.ASCII.GetString(message.Payload), out var json)
                    && HeaterState.Parse(json) is { } state)
                    yield return state;
            }

            if (subscription is null) await Task.Delay(ReplyTimeout, ct);
        }
    }

    private static HeaterInfo? ParseInfo(byte[] payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var r = doc.RootElement;
            return new HeaterInfo(r.GetProperty("name").GetString()!, r.GetProperty("modelid").GetString()!,
                r.GetProperty("device_id").GetString()!);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
