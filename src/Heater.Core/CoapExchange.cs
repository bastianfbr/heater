using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Heater.Core;

/// <summary>Échanges communs au suivi de l'état et à l'envoi des commandes.</summary>
internal static class CoapExchange
{
    public const string SyncPath = "/sys/dev/sync";

    public static CoapMessage Request(CoapType type, byte code, string path, bool observe = false)
    {
        var message = new CoapMessage(type, code, (ushort)RandomNumberGenerator.GetInt32(65536), RandomNumberGenerator.GetBytes(4));
        if (observe) message.Options.Add((CoapMessage.Observe, []));
        message.Options.AddRange(CoapMessage.PathOptions(path));
        return message;
    }

    /// <summary>Ouvre une session. Rend le compteur donné par l'appareil, ou null sans réponse.</summary>
    public static async Task<string?> SyncAsync(UdpClient udp, TimeSpan timeout, CancellationToken ct)
    {
        var nonce = Encoding.ASCII.GetBytes(Convert.ToHexString(RandomNumberGenerator.GetBytes(4)));
        var request = Request(CoapType.NonConfirmable, CoapMessage.Post, SyncPath) with { Payload = nonce };
        await udp.SendAsync(request.Encode(), ct);
        return await ReceiveAsync(udp, request.Token, timeout, ct) is { Payload.Length: > 0 } reply
            ? Encoding.ASCII.GetString(reply.Payload)
            : null;
    }

    /// <summary>Attend la réponse portant ce jeton. Null après le délai.</summary>
    public static async Task<CoapMessage?> ReceiveAsync(UdpClient udp, byte[] token, TimeSpan timeout, CancellationToken ct)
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
}
