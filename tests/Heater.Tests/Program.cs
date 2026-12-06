using System.Net;
using Heater.Core;
using Heater.Simulator;

// Tests sans paquet externe : dotnet run --project tests/Heater.Tests
var failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine((ok ? "OK    " : "ÉCHEC ") + name);
    if (!ok) failures++;
}

const string Vector = "0000002ABD835B4C8B6F172ECCF2565BD6043DEDE08585427D85D887F2739A06DE1AA555B9F580EE08404C4AA331EE8AE710C669";
Check("déchiffre une trame produite par openssl", PhilipsCrypto.TryDecrypt(Vector, out var clear) && clear == "vecteur openssl");
Check("chiffre à l'identique", PhilipsCrypto.Encrypt("0000002A", "vecteur openssl") == Vector);
Check("rejette une empreinte fausse", !PhilipsCrypto.TryDecrypt(Vector[..^1] + (Vector[^1] == '0' ? '1' : '0'), out _));
Check("rejette une trame tronquée", !PhilipsCrypto.TryDecrypt("ABCD", out _));

var message = new CoapMessage(CoapType.Confirmable, CoapMessage.Get, 4242, [1, 2, 3, 4]) { Payload = [9, 8] };
message.Options.Add((CoapMessage.Observe, []));
message.Options.AddRange(CoapMessage.PathOptions("/sys/dev/status"));
message.Options.Add((60, new byte[300]));
var back = CoapMessage.Decode(message.Encode());
Check("CoAP aller-retour", back is { MessageId: 4242, Path: "/sys/dev/status" } && back.Payload.SequenceEqual(message.Payload) && back.Options.Count == 5);
Check("CoAP rejette un datagramme invalide", CoapMessage.Decode([0x4F, 1, 0, 0]) is null && CoapMessage.Decode([0x40, 1, 0, 0, 0xB9]) is null);

var state = HeaterState.Parse(FakeHeater.StateJson(187));
Check("interprète l'état", state is { IsOn: true, Mode: HeaterMode.Low, Activity: HeatingActivity.Low, TargetTemperature: 20, RoomTemperature: 18.7, Oscillating: true, ChildLock: false, Beep: true });
var standby = HeaterState.Parse("""{"state":{"reported":{"D03102":0,"D0310A":3,"D0310C":-16,"D0313F":0,"D03224":176}}}""");
Check("interprète l'appareil éteint", standby is { IsOn: false, Mode: HeaterMode.Standby, Activity: HeatingActivity.Off });
Check("rejette un JSON incomplet", HeaterState.Parse("{}") is null && HeaterState.Parse("pas du json") is null);

await using (var fake = new FakeHeater(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromMilliseconds(50), sendGarbageFirst: true))
{
    var found = await HeaterClient.DiscoverAsync([fake.EndPoint], TimeSpan.FromMilliseconds(500));
    Check("découvre le simulateur", found is [{ Info.Name: "Simulateur" }]);

    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var received = new List<HeaterState>();
    try
    {
        await foreach (var s in new HeaterClient(fake.EndPoint).WatchAsync(limit.Token))
        {
            received.Add(s);
            if (received.Count == 3) break;
        }
    }
    catch (OperationCanceledException) { }
    Check("suit l'état malgré un message illisible", received.Count == 3);
}

await using (var slow = new FakeHeater(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromMinutes(5)))
{
    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var count = 0;
    try
    {
        var client = new HeaterClient(slow.EndPoint) { SilenceTimeout = TimeSpan.FromMilliseconds(200) };
        await foreach (var _ in client.WatchAsync(limit.Token))
            if (++count == 2) break;
    }
    catch (OperationCanceledException) { }
    Check("se réabonne après un silence", count == 2);
}

Check("calcule l'adresse de broadcast", NetworkTargets.BroadcastOf(IPAddress.Parse("10.1.5.9"), IPAddress.Parse("255.255.252.0")).ToString() == "10.1.7.255");

Check("texte et tonalité en chauffe", StateText.ToneOf(state!) == Tone.Heating && StateText.Status(state!) == "Chauffe · bas");
Check("texte et tonalité à l'arrêt", StateText.ToneOf(standby!) == Tone.Off && StateText.Status(standby!) == "Éteint");
Check("ventilation et attente", StateText.ToneOf(state! with { Mode = HeaterMode.Ventilation }) == Tone.Ventilation
    && StateText.ToneOf(state! with { Activity = HeatingActivity.Idle }) == Tone.Idle);
Check("minuterie", StateText.Timer(state!) == "Désactivée" && StateText.Timer(state! with { TimerIndex = 3 }) == "2 h"
    && StateText.Timer(state! with { TimerIndex = 3, TimerRemainingMinutes = 65 }) == "1 h 05 restantes");

await using (var fake = new FakeHeater(new IPEndPoint(IPAddress.Loopback, 0), TimeSpan.FromMinutes(5)))
{
    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    int searches = 0, states = 0;
    var monitor = new HeaterMonitor(_ => Task.FromResult<IPEndPoint?>(++searches == 1 ? null : fake.EndPoint))
    {
        RetryDelay = TimeSpan.FromMilliseconds(50),
        LostAfter = TimeSpan.FromMilliseconds(300),
    };
    try
    {
        await monitor.RunAsync(s => { if (s is not null && ++states == 2) limit.Cancel(); }, limit.Token);
    }
    catch (OperationCanceledException) { }
    Check("recherche à nouveau un chauffage silencieux", states == 2 && searches >= 3);
}

Check("un texte par résultat de commande",
    Enum.GetValues<CommandOutcome>().Select(StateText.Outcome).Distinct().Count() == Enum.GetValues<CommandOutcome>().Length);

await CommandTests.RunAsync(Check);

Console.WriteLine(failures == 0 ? "Tous les tests passent." : $"{failures} échec(s).");
return failures;
