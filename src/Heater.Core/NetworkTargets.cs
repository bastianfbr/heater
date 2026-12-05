using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Heater.Core;

public static class NetworkTargets
{
    /// <summary>Adresses de broadcast IPv4 des interfaces actives.</summary>
    public static IReadOnlyList<IPEndPoint> Broadcast() =>
        [.. NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(a => new IPEndPoint(BroadcastOf(a.Address, a.IPv4Mask), HeaterClient.DefaultPort))
            .Distinct()];

    public static IPAddress BroadcastOf(IPAddress address, IPAddress mask)
    {
        var m = mask.GetAddressBytes();
        return new IPAddress(address.GetAddressBytes().Select((b, i) => (byte)(b | ~m[i])).ToArray());
    }
}
