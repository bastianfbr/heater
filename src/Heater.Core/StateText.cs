namespace Heater.Core;

public enum Tone { Off, Idle, Ventilation, Heating }

/// <summary>Textes et tonalité affichés, indépendants de l'interface.</summary>
public static class StateText
{
    public static Tone ToneOf(HeaterState s) =>
        !s.IsOn ? Tone.Off
        : s.Mode == HeaterMode.Ventilation ? Tone.Ventilation
        : s.Activity is HeatingActivity.Low or HeatingActivity.Medium or HeatingActivity.High ? Tone.Heating
        : Tone.Idle;

    public static string Status(HeaterState s) => ToneOf(s) switch
    {
        Tone.Off => "Éteint",
        Tone.Ventilation => "Ventilation · air non chauffé",
        Tone.Idle => "En attente",
        _ => s.Activity switch
        {
            HeatingActivity.Low => "Chauffe · bas",
            HeatingActivity.Medium => "Chauffe · moyen",
            _ => "Chauffe · fort",
        },
    };

    public static string Outcome(CommandOutcome outcome) => outcome switch
    {
        CommandOutcome.Confirmed => "confirmée",
        CommandOutcome.Unconfirmed => "sans effet constaté",
        CommandOutcome.Failed => "sans réponse",
        CommandOutcome.Unavailable => "chauffage hors de portée",
        _ => "une commande est déjà en cours",
    };

    /// <summary>Index 2 = 1 h … 13 = 12 h (table communautaire).</summary>
    public static string Timer(HeaterState s)
    {
        if (s.TimerIndex == 0) return "Désactivée";
        if (s.TimerRemainingMinutes > 0)
            return $"{s.TimerRemainingMinutes / 60} h {s.TimerRemainingMinutes % 60:00} restantes";
        return s.TimerIndex is >= 2 and <= 13 ? $"{s.TimerIndex - 1} h" : "Activée";
    }
}
