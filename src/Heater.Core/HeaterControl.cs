using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Heater.Core;

/// <summary>
/// Envoie une commande sur /sys/dev/control. Forme tirée d'aioairctrl, à confirmer
/// sur l'appareil. À n'appeler qu'à la suite d'un geste de la personne (D-009).
/// </summary>
public sealed class HeaterControl(IPEndPoint endPoint)
{
    private const string ControlPath = "/sys/dev/control";
    private const int Attempts = 2;

    public TimeSpan ReplyTimeout { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>Vrai si l'appareil répond « success ». Une seule nouvelle tentative.</summary>
    public async Task<bool> SendAsync(HeaterCommand command, CancellationToken ct = default)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            try
            {
                using var udp = new UdpClient(endPoint.AddressFamily);
                udp.Connect(endPoint);
                var counter = await CoapExchange.SyncAsync(udp, ReplyTimeout, ct);
                if (!uint.TryParse(counter, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n)) continue;

                // Le compteur est incrémenté avant chaque message chiffré.
                var frame = PhilipsCrypto.Encrypt(unchecked(n + 1).ToString("X8"), command.ToJson());
                var request = CoapExchange.Request(CoapType.NonConfirmable, CoapMessage.Post, ControlPath)
                    with { Payload = Encoding.ASCII.GetBytes(frame) };
                await udp.SendAsync(request.Encode(), ct);
                if (await CoapExchange.ReceiveAsync(udp, request.Token, ReplyTimeout, ct) is { } reply && IsSuccess(reply.Payload))
                    return true;
            }
            catch (SocketException) { /* réseau indisponible : compte comme un essai */ }
        }
        return false;
    }

    private static bool IsSuccess(byte[] payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String && status.GetString() == "success";
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
