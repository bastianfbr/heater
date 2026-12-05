using System.Buffers.Binary;

namespace Heater.Core;

public enum CoapType : byte { Confirmable = 0, NonConfirmable = 1, Acknowledgement = 2, Reset = 3 }

/// <summary>Sous-ensemble de CoAP (RFC 7252) suffisant pour le chauffage.</summary>
public sealed record CoapMessage(CoapType Type, byte Code, ushort MessageId, byte[] Token)
{
    public const byte Empty = 0x00, Get = 0x01, Post = 0x02, Content = 0x45, NotFound = 0x84;
    public const int Observe = 6, UriPath = 11;

    public List<(int Number, byte[] Value)> Options { get; init; } = [];
    public byte[] Payload { get; init; } = [];

    public string Path => "/" + string.Join('/',
        Options.Where(o => o.Number == UriPath).Select(o => System.Text.Encoding.UTF8.GetString(o.Value)));

    public static IEnumerable<(int, byte[])> PathOptions(string path) =>
        path.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => (UriPath, System.Text.Encoding.UTF8.GetBytes(s)));

    public byte[] Encode()
    {
        var o = new MemoryStream();
        o.WriteByte((byte)(0x40 | ((int)Type << 4) | Token.Length));
        o.WriteByte(Code);
        o.WriteByte((byte)(MessageId >> 8));
        o.WriteByte((byte)MessageId);
        o.Write(Token);
        var previous = 0;
        foreach (var (number, value) in Options.OrderBy(x => x.Number))
        {
            var (delta, deltaExt) = Split(number - previous);
            var (length, lengthExt) = Split(value.Length);
            o.WriteByte((byte)((delta << 4) | length));
            o.Write(deltaExt);
            o.Write(lengthExt);
            o.Write(value);
            previous = number;
        }
        if (Payload.Length > 0)
        {
            o.WriteByte(0xFF);
            o.Write(Payload);
        }
        return o.ToArray();
    }

    private static (int, byte[]) Split(int v)
    {
        if (v < 13) return (v, []);
        if (v < 269) return (13, [(byte)(v - 13)]);
        var ext = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(ext, (ushort)(v - 269));
        return (14, ext);
    }

    /// <summary>Renvoie null si le datagramme n'est pas un message CoAP valide.</summary>
    public static CoapMessage? Decode(ReadOnlySpan<byte> d)
    {
        if (d.Length < 4 || d[0] >> 6 != 1) return null;
        var tokenLength = d[0] & 0x0F;
        if (tokenLength > 8 || d.Length < 4 + tokenLength) return null;
        var message = new CoapMessage((CoapType)((d[0] >> 4) & 3), d[1],
            BinaryPrimitives.ReadUInt16BigEndian(d[2..]), d.Slice(4, tokenLength).ToArray());
        var i = 4 + tokenLength;
        var number = 0;
        while (i < d.Length)
        {
            if (d[i] == 0xFF) return message with { Payload = d[(i + 1)..].ToArray() };
            int delta = d[i] >> 4, length = d[i] & 0x0F;
            i++;
            if (!Extend(d, ref i, ref delta) || !Extend(d, ref i, ref length) || i + length > d.Length) return null;
            number += delta;
            message.Options.Add((number, d.Slice(i, length).ToArray()));
            i += length;
        }
        return message;
    }

    private static bool Extend(ReadOnlySpan<byte> d, ref int i, ref int v)
    {
        if (v < 13) return true;
        if (v == 13 && i < d.Length) { v = d[i++] + 13; return true; }
        if (v == 14 && i + 1 < d.Length) { v = BinaryPrimitives.ReadUInt16BigEndian(d[i..]) + 269; i += 2; return true; }
        return false;
    }
}
