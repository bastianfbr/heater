using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Heater.App;

/// <summary>
/// Interrupteur marche/arrêt. Il n'envoie que sur un geste (D-009) ; écrire IsOn depuis
/// le code, pour suivre l'état annoncé, ne commande rien.
/// </summary>
internal sealed class PowerSwitch
{
    private readonly ToggleSwitch _switch;
    private readonly Func<HeaterCommand, Task<CommandOutcome>> _send;
    private readonly Action<string> _report;
    private HeaterState? _state;
    private bool _sending, _updating;

    public PowerSwitch(Grid host, TextBlock plainText, Func<HeaterCommand, Task<CommandOutcome>> send, Action<string> report)
    {
        _send = send;
        _report = report;
        plainText.Visibility = Visibility.Collapsed;
        _switch = new ToggleSwitch
        {
            OnContent = "Allumé", OffContent = "Éteint", MinWidth = 0, IsEnabled = false,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        AutomationProperties.SetName(_switch, "Alimentation");
        host.Children.Add(_switch);
        _switch.Toggled += async (_, _) => await ToggleAsync();
    }

    public void Show(HeaterState? state, Palette palette)
    {
        _state = state;
        // Les couleurs du modèle sont lues quand l'état visuel change : on les met à jour d'avance.
        foreach (var key in new[] { "ToggleSwitchFillOn", "ToggleSwitchFillOnPointerOver", "ToggleSwitchFillOnPressed" })
            _switch.Resources[key] = palette.Accent;
        foreach (var key in new[] { "ToggleSwitchStrokeOn", "ToggleSwitchStrokeOnPointerOver", "ToggleSwitchStrokeOnPressed" })
            _switch.Resources[key] = palette.Accent;
        foreach (var key in new[] { "ToggleSwitchKnobFillOn", "ToggleSwitchKnobFillOnPointerOver", "ToggleSwitchKnobFillOnPressed" })
            _switch.Resources[key] = Palette.Solid(0x1A1A1A);
        Refresh();
    }

    private async Task ToggleAsync()
    {
        // Un changement qui vient du code est égal à l'état annoncé : il ne commande rien.
        if (_updating || _sending || _state is not { } state || _switch.IsOn == state.IsOn) return;
        var wanted = _switch.IsOn;
        _sending = true;
        Refresh();
        _report($"{(wanted ? "Marche" : "Arrêt")} : envoi…");
        try
        {
            var outcome = await _send(HeaterCommand.Power(wanted));
            _report($"{(wanted ? "Marche" : "Arrêt")} : {StateText.Outcome(outcome)}");
        }
        catch (OperationCanceledException) { /* fermeture de l'application */ }
        finally
        {
            _sending = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        _switch.IsEnabled = !_sending && _state is not null;
        if (!_sending)
        {
            _updating = true;
            _switch.IsOn = _state?.IsOn ?? false;
            _updating = false;
        }
    }
}
