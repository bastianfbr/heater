using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Heater.App;

/// <summary>
/// Curseur de consigne (15 à 30 °C, un cran par degré). Il ne commande qu'au relâchement
/// (souris, doigt ou clavier) ou au clic sur une graduation, et revient toujours à la
/// consigne annoncée par le chauffage (D-009).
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
    private readonly TickRow _ticks;
    private readonly TextBlock _text, _hint;
    private readonly Func<HeaterCommand, Task<CommandOutcome>> _send;
    private readonly Action<string> _report;
    private Shape? _fill;
    private HeaterState? _state;
    private Brush _accent = Palette.Solid(0xC9C9C9);
    private bool _sending, _updating, _dirty;

    public TargetControl(Grid host, ProgressBar bar, TextBlock text, Func<HeaterCommand, Task<CommandOutcome>> send, Action<string> report)
    {
        _text = text;
        _send = send;
        _report = report;
        _slider = new Slider
        {
            Minimum = Lowest, Maximum = Highest, StepFrequency = 1,
            SnapsTo = SliderSnapsTo.StepValues, IsEnabled = false,
        };
        _ticks = new TickRow(Lowest, Highest, v => _ = PickAsync(v));
        _hint = new TextBlock { FontSize = 12, Foreground = Palette.Solid(0xC5C5C5), Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(_slider, "Consigne");
        bar.Visibility = Visibility.Collapsed;
        _slider.Loaded += (_, _) =>
        {
            _fill = FindFill(_slider);
            ApplyFill();
        };
        for (var row = 0; row < 3; row++) host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(_ticks.Element, 1);
        Grid.SetRow(_hint, 2);
        _ticks.Element.Margin = new Thickness(0, -4, 0, 0);
        foreach (var element in new UIElement[] { _slider, _ticks.Element, _hint }) host.Children.Add(element);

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
        _accent = palette.Accent;
        foreach (var key in AccentKeys) _slider.Resources[key] = palette.Accent;
        ApplyFill();
        Refresh();
    }

    // Le modèle lit la couleur du remplissage une seule fois : on la pose directement.
    private void ApplyFill()
    {
        if (_fill is not null) _fill.Fill = _accent;
    }

    private static Shape? FindFill(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Shape { Name: "HorizontalDecreaseRect" } fill) return fill;
            if (FindFill(child) is { } found) return found;
        }
        return null;
    }

    /// <summary>Clic sur une graduation : même chemin que le relâchement du curseur.</summary>
    private async Task PickAsync(int value)
    {
        if (_sending || _state is not { IsOn: true }) return;
        _slider.Value = value;
        _dirty = true;
        await CommitAsync();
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
        _ticks.Show(shown, _slider.IsEnabled, _accent);
        var autoPlus = _state is null || _state.Mode == HeaterMode.AutoPlus;
        _hint.Text = autoPlus ? "" : "La consigne s’applique en mode Auto+";
        _hint.Visibility = autoPlus ? Visibility.Collapsed : Visibility.Visible;
    }
}
