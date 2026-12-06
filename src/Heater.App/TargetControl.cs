using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace Heater.App;

/// <summary>
/// Curseur de consigne (1 à 37 °C). Il ne commande qu'au relâchement (souris, doigt ou
/// clavier) et revient toujours à la consigne annoncée par le chauffage (D-009).
/// </summary>
internal sealed class TargetControl
{
    private static readonly string[] AccentKeys =
    [
        "SliderTrackValueFill", "SliderTrackValueFillPointerOver", "SliderTrackValueFillPressed", "SliderThumbBackground",
    ];

    /// <summary>Plage proposée par le curseur ; l'appareil accepte 1 à 37 (<see cref="HeaterCommand"/>).</summary>
    internal const int Lowest = 15, Highest = 30;

    private readonly Slider _slider;
    private readonly TextBlock _text;
    private readonly Func<HeaterCommand, Task<CommandOutcome>> _send;
    private readonly Action<string> _report;
    private HeaterState? _state;
    private bool _sending, _updating, _dirty;

    public TargetControl(Grid host, ProgressBar bar, TextBlock text, Func<HeaterCommand, Task<CommandOutcome>> send, Action<string> report)
    {
        _text = text;
        _send = send;
        _report = report;
        _slider = new Slider
        {
            Minimum = Lowest, Maximum = Highest, StepFrequency = 1,
            TickFrequency = 1, TickPlacement = TickPlacement.BottomRight,
            SnapsTo = SliderSnapsTo.StepValues, IsEnabled = false,
        };
        _slider.Resources["SliderTickBarFill"] = Palette.Solid(0xA0A0A0);
        AutomationProperties.SetName(_slider, "Consigne");
        host.Children.Add(_slider);
        bar.Visibility = Visibility.Collapsed;

        // Écrire Value depuis le code ne passe pas par ces gestes : rien ne part.
        _slider.ValueChanged += (_, _) =>
        {
            if (_updating) return;
            _dirty = true;
            ShowValue();
        };
        var release = new PointerEventHandler((_, _) => _ = CommitAsync());
        _slider.AddHandler(UIElement.PointerReleasedEvent, release, true);
        _slider.AddHandler(UIElement.PointerCaptureLostEvent, release, true);
        _slider.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler((_, _) => _ = CommitAsync()), true);
        // Molette ou focus perdu sans relâchement : rien n'est envoyé, on revient à l'état réel.
        _slider.LostFocus += (_, _) =>
        {
            if (_sending) return;
            _dirty = false;
            Refresh();
        };
    }

    public void Show(HeaterState? state, Palette palette)
    {
        _state = state;
        foreach (var key in AccentKeys) _slider.Resources[key] = palette.Accent;
        Refresh();
    }

    private async Task CommitAsync()
    {
        if (_sending || !_dirty || _state is not { IsOn: true } state) return;
        var wanted = (int)Math.Round(_slider.Value);
        _dirty = false;
        if (wanted == state.TargetTemperature)
        {
            Refresh();
            return;
        }

        _sending = true;
        Refresh();
        _report($"Consigne {wanted} °C : envoi…");
        try
        {
            var outcome = await _send(HeaterCommand.Target(wanted));
            _report($"Consigne : {StateText.Outcome(outcome)}");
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
        _slider.IsEnabled = !_sending && _state is { IsOn: true };
        if (!_sending && !_dirty && _state is not null)
        {
            _updating = true;
            _slider.Value = _state.TargetTemperature;
            _updating = false;
        }
        ShowValue();
    }

    private void ShowValue()
    {
        // Hors geste, on écrit la consigne réelle : elle peut sortir de la plage du curseur.
        var shown = _dirty || _sending ? (int)Math.Round(_slider.Value) : _state?.TargetTemperature;
        _text.Text = _state is null || shown is null ? "–" : $"{shown} °C";
        AutomationProperties.SetName(_slider, $"Consigne : {_text.Text}");
    }
}
