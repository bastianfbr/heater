using System.Text;
using System.Text.Json;
using Heater.Core;

namespace Heater.Simulator;

public sealed partial class FakeHeater
{
    private readonly Dictionary<string, int> _changes = [];
    private readonly List<string> _commands = [];

    /// <summary>Nombre de prochaines commandes refusées.</summary>
    public int RefuseControls { get; set; }
    /// <summary>Ne répond à aucune commande.</summary>
    public bool IgnoreControls { get; set; }
    /// <summary>Répond « success » sans rien changer.</summary>
    public bool AcceptWithoutApplying { get; set; }
    /// <summary>Un sync coupe l'abonnement en cours (comportement inconnu sur le vrai appareil).</summary>
    public bool SyncDropsSubscription { get; set; }

    /// <summary>Commandes déchiffrées reçues, refusées comprises.</summary>
    public IReadOnlyList<string> Commands
    {
        get { lock (_changes) return [.. _commands]; }
    }

    private IReadOnlyDictionary<string, int> Snapshot()
    {
        lock (_changes) return new Dictionary<string, int>(_changes);
    }

    /// <summary>Réponse à une commande ; null pour rester muet.</summary>
    private string? Apply(byte[] payload)
    {
        const string failed = """{"status":"failed"}""";
        var frame = Encoding.ASCII.GetString(payload);
        // Le compteur attendu est celui du sync, plus un.
        if (!frame.StartsWith("00000002", StringComparison.Ordinal) || !PhilipsCrypto.TryDecrypt(frame, out var json)) return failed;

        lock (_changes)
        {
            _commands.Add(json);
            if (IgnoreControls) return null;
            if (RefuseControls > 0)
            {
                RefuseControls--;
                return failed;
            }
            if (!AcceptWithoutApplying) Merge(json);
            return """{"status":"success"}""";
        }
    }

    private void Merge(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var desired = doc.RootElement.GetProperty("state").GetProperty("desired");
        foreach (var property in desired.EnumerateObject())
            if (property.Value.ValueKind == JsonValueKind.Number)
                _changes[property.Name] = property.Value.GetInt32();

        if (!desired.TryGetProperty("D03102", out var power)) return;
        if (power.GetInt32() == 0) (_changes["D0310C"], _changes["D0313F"]) = (-16, 0); // relevé à l'arrêt
        else if (!desired.TryGetProperty("D0310C", out _))
        {
            _changes.Remove("D0310C"); // supposé : l'appareil reprend un mode
            _changes.Remove("D0313F");
        }
    }
}
