using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Heater.Core;

public sealed record DiscoveredHeater(IPEndPoint EndPoint, HeaterInfo Info);

/// <summary>Client en LECTURE SEULE : il n'existe volontairement aucune méthode de commande.</summary>
public sealed class HeaterClient(IPEndPoint endPoint)
{
    public const int DefaultPort = 5683;
    private const string InfoPath = "/sys/dev/info", SyncPath = "/sys/dev/sync", StatusPath = "/sys/dev/status";

    public TimeSpan ReplyTimeout { get; init; } = TimeSpan.FromSeconds(3);
    /// <summary>Sans notification pendant ce délai, l'abonnement est refait.</summary>
    public TimeSpan SilenceTimeout { get; init; } = TimeSpan.FromSeconds(60);

    public static async Task<IReadOnlyList<DiscoveredHeater>> DiscoverAsync(
        IEnumerable<IPEndPoint> targets, TimeSpan duration, CancellationToken ct = default)
    {
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        var request = Request(CoapType.NonConfirmable, CoapMessage.Get, InfoPath);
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
                if (await SyncAsync(udp, ct))
                {
                    subscription = Request(CoapType.Confirmable, CoapMessage.Get, StatusPath, observe: true);
                    await udp.SendAsync(subscription.Encode(), ct);
                }
            }
            catch (SocketException) { subscription = null; }

            while (subscription is not null)
            {
                CoapMessage? message;
                try { message = await ReceiveAsync(udp, subscription.Token, SilenceTimeout, ct); }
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

    private async Task<bool> SyncAsync(UdpClient udp, CancellationToken ct)
    {
        var nonce = Encoding.ASCII.GetBytes(Convert.ToHexString(RandomNumberGenerator.GetBytes(4)));
        var request = Request(CoapType.NonConfirmable, CoapMessage.Post, SyncPath) with { Payload = nonce };
        await udp.SendAsync(request.Encode(), ct);
        return await ReceiveAsync(udp, request.Token, ReplyTimeout, ct) is { Payload.Length: > 0 };
    }

    /// <summary>Attend la réponse portant ce jeton. Null après le délai.</summary>
    private static async Task<CoapMessage?> ReceiveAsync(UdpClient udp, byte[] token, TimeSpan timeout, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(timeout);
        try
        {
            while (true)
            {
                var message = CoapMessage.Decode((await udp.ReceiveAsync(limit.Token)).Buffer);
                if (message is null || message.Code == CoapMessage.Empty || !message.Token.SequenceEqual(token)) continue;
                if (message.Type == CoapType.Confirmable)
                    await udp.SendAsync(new CoapMessage(CoapType.Acknowledgement, CoapMessage.Empty, message.MessageId, []).Encode(), limit.Token);
                return message;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private static CoapMessage Request(CoapType type, byte code, string path, bool observe = false)
    {
        var message = new CoapMessage(type, code, (ushort)RandomNumberGenerator.GetInt32(65536), RandomNumberGenerator.GetBytes(4));
        if (observe) message.Options.Add((CoapMessage.Observe, []));
        message.Options.AddRange(CoapMessage.PathOptions(path));
        return message;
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
