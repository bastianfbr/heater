using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Heater.App;

/// <summary>
/// Les cinq modes en boutons. Un bouton n'agit que sur un clic (D-009), et seulement chauffage
/// allumé : la commande de mode contient D03102 = 1 et allumerait sinon l'appareil.
/// </summary>
internal sealed class ModeButtons
{
    private static readonly (HeaterMode Mode, string Label, string Name)[] Modes =
    [
        (HeaterMode.AutoPlus, "Auto+", "Auto+"), (HeaterMode.Low, "Bas", "Chauffe basse"),
        (HeaterMode.Medium, "Moyen", "Chauffe moyenne"), (HeaterMode.High, "Fort", "Chauffe forte"),
        (HeaterMode.Ventilation, "Ventil.", "Ventilation"),
    ];

    private readonly List<(HeaterMode Mode, string Name, Button Button)> _buttons = [];
    private readonly Func<HeaterCommand, Task<CommandOutcome>> _send;
    private readonly Action<string> _report;
    private HeaterState? _state;
    private Palette _palette = Palette.For(Tone.Off);
    private bool _sending;

    public ModeButtons(Grid grid, Func<HeaterCommand, Task<CommandOutcome>> send, Action<string> report)
    {
        _send = send;
        _report = report;
        foreach (var (mode, label, name) in Modes)
        {
            var button = new Button
            {
                Content = Indicators.Centered(label), Padding = new Thickness(0), CornerRadius = new CornerRadius(4),
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center, IsEnabled = false,
            };
            button.Click += async (_, _) => await ChooseAsync(mode, name);
            Grid.SetColumn(button, grid.Children.Count);
            grid.Children.Add(button);
            _buttons.Add((mode, name, button));
        }
    }

    public void Show(HeaterState? state, Palette palette)
    {
        _state = state;
        _palette = palette;
        Refresh();
    }

    private async Task ChooseAsync(HeaterMode mode, string name)
    {
        if (_sending || _state is not { IsOn: true } state || state.Mode == mode) return;
        _sending = true;
        Refresh();
        _report($"{name} : envoi…");
        try
        {
            var outcome = await _send(HeaterCommand.Mode(mode));
            _report($"{name} : {StateText.Outcome(outcome)}");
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
        foreach (var (mode, name, button) in _buttons)
        {
            var active = _state is { IsOn: true } && _state.Mode == mode;
            button.IsEnabled = !_sending && _state is { IsOn: true };
            var (back, fore, edge) = active
                ? (_palette.Accent, Palette.Solid(0x1A1A1A), _palette.Accent)
                : (Palette.Solid(0x373737), Palette.Solid(0xFFFFFF), Palette.Solid(0x454545));
            button.Background = back;
            button.Foreground = fore;
            button.BorderBrush = edge;
            // Le survol et l'appui gardent les couleurs du bouton.
            foreach (var state in new[] { "", "PointerOver", "Pressed" })
            {
                button.Resources[$"ButtonBackground{state}"] = back;
                button.Resources[$"ButtonForeground{state}"] = fore;
                button.Resources[$"ButtonBorderBrush{state}"] = edge;
            }
            AutomationProperties.SetName(button, active ? $"{name}, actif" : name);
        }
    }
}
