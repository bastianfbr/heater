using System.Text.Json;

namespace Heater.Core;

public enum HeaterMode { Unknown, AutoPlus, Low, Medium, High, Ventilation, Standby }

public enum HeatingActivity { Unknown, Off, Idle, Ventilating, Low, Medium, High }

public sealed record HeaterInfo(string Name, string Model, string DeviceId);

public sealed record HeaterState(
    string Name, string Model, string Firmware,
    bool IsOn, HeaterMode Mode, HeatingActivity Activity,
    int TargetTemperature, double RoomTemperature,
    bool Oscillating, bool ChildLock, bool Beep,
    int TimerIndex, int TimerRemainingMinutes,
    int ErrorCode, int Rssi)
{
    /// <summary>Lit un document d'état déchiffré. Null s'il ne contient pas l'essentiel.</summary>
    public static HeaterState? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement.GetProperty("state").GetProperty("reported");

            int? Number(string key) =>
                r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
            string Text(string key) =>
                r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

            if (Number("D03102") is not { } power || Number("D03224") is not { } temperature) return null;
            var isOn = power == 1;

            var mode = (Number("D0310A"), Number("D0310C")) switch
            {
                (_, -16) => HeaterMode.Standby, // relevé sur l'appareil éteint
                (1, -127) => HeaterMode.Ventilation,
                (3, 0) => HeaterMode.AutoPlus,
                (3, 65) => HeaterMode.High,
                (3, 66) => HeaterMode.Low,
                (3, 67) => HeaterMode.Medium,
                _ => HeaterMode.Unknown,
            };
            var activity = !isOn ? HeatingActivity.Off : Number("D0313F") switch
            {
                65 => HeatingActivity.High,
                66 => HeatingActivity.Low,
                67 => HeatingActivity.Medium,
                -16 => HeatingActivity.Idle,
                0 => HeatingActivity.Ventilating, // vaut aussi 0 à l'arrêt, traité plus haut
                _ => HeatingActivity.Unknown,
            };

            return new HeaterState(
                Text("D01S03"), Text("D01S05"), Text("D01S12"),
                isOn, mode, activity,
                Number("D0310E") ?? 0, temperature / 10.0,
                Number("D0320F") is > 0, Number("D03103") == 1, Number("D03130") is > 0,
                Number("D03110") ?? 0, Number("D03211") ?? 0,
                Number("D03240") ?? 0, Number("rssi") ?? 0);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
