using System.Text.Json;

namespace Heater.Core;

/// <summary>
/// Une commande permise. Il n'y a volontairement pas de moyen d'écrire une clé libre :
/// seules les valeurs ci-dessous peuvent partir vers l'appareil.
/// </summary>
public sealed class HeaterCommand
{
    public const int MinTarget = 1, MaxTarget = 37;

    private readonly (string Key, int Value)[] _values;
    private readonly Func<HeaterState, bool> _applied;

    private HeaterCommand(Func<HeaterState, bool> applied, params (string, int)[] values)
    {
        _applied = applied;
        _values = values;
    }

    public static HeaterCommand Power(bool on) => new(s => s.IsOn == on, ("D03102", on ? 1 : 0));

    public static HeaterCommand Oscillation(bool on) => new(s => s.Oscillating == on, ("D0320F", on ? 45 : 0));

    public static HeaterCommand Target(int celsius)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(celsius, MinTarget);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(celsius, MaxTarget);
        return new(s => s.TargetTemperature == celsius, ("D0310E", celsius));
    }

    /// <summary>Attention : choisir un mode allume le chauffage (combinaisons de la source).</summary>
    public static HeaterCommand Mode(HeaterMode mode)
    {
        var (family, code) = mode switch
        {
            HeaterMode.AutoPlus => (3, 0),
            HeaterMode.High => (3, 65),
            HeaterMode.Low => (3, 66),
            HeaterMode.Medium => (3, 67),
            HeaterMode.Ventilation => (1, -127),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Mode non réglable."),
        };
        return new(s => s.IsOn && s.Mode == mode, ("D03102", 1), ("D0310A", family), ("D0310C", code));
    }

    /// <summary>Vrai si l'état annoncé par l'appareil reflète la commande.</summary>
    public bool IsAppliedBy(HeaterState state) => _applied(state);

    public string ToJson()
    {
        var desired = new Dictionary<string, object> { ["CommandType"] = "app", ["DeviceId"] = "", ["EnduserId"] = "" };
        foreach (var (key, value) in _values) desired[key] = value;
        return JsonSerializer.Serialize(new { state = new { desired } });
    }
}
