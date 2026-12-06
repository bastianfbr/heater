using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Heater.App;

/// <summary>
/// Tuile qui commande réellement. Elle n'agit que sur un clic (D-009) et revient
/// toujours à l'état annoncé par le chauffage.
/// </summary>
internal sealed class CommandTile
{
    private readonly string _name;
    private readonly Func<HeaterState, bool> _read;
    private readonly TextBlock _status = Indicators.Centered("–");
    private HeaterState? _state;
    private Palette _palette = Palette.For(Tone.Off);
    private bool _sending;

    public ToggleButton Button { get; }

    public CommandTile(string name, Func<HeaterState, bool> read, Func<bool, HeaterCommand> command,
        Func<HeaterCommand, Task<CommandOutcome>> send, Action<string> report)
    {
        _name = name;
        _read = read;
        var content = new StackPanel();
        content.Children.Add(Indicators.Centered(name));
        content.Children.Add(_status);
        Button = new ToggleButton
        {
            Content = content, Padding = new Thickness(0), CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center, IsEnabled = false,
        };
        foreach (var (key, color) in new[]
        {
            ("ToggleButtonBackgroundChecked", 0x404040), ("ToggleButtonBackgroundCheckedPointerOver", 0x4A4A4A),
            ("ToggleButtonBackgroundCheckedPressed", 0x373737), ("ToggleButtonForegroundChecked", 0xFFFFFF),
            ("ToggleButtonForegroundCheckedPointerOver", 0xFFFFFF), ("ToggleButtonForegroundCheckedPressed", 0xC9C9C9),
            ("ToggleButtonBorderBrushChecked", 0xC9C9C9), ("ToggleButtonBorderBrushCheckedPointerOver", 0xFFFFFF),
        })
            Button.Resources[key] = Palette.Solid(color);

        // Click ne se déclenche que sur un geste, jamais quand IsChecked est écrit par le code.
        Button.Click += async (_, _) =>
        {
            var wanted = Button.IsChecked == true;
            _sending = true;
            Refresh();
            report($"{name} : envoi…");
            try
            {
                var outcome = await send(command(wanted));
                report($"{name} : {StateText.Outcome(outcome)}");
            }
            catch (OperationCanceledException) { /* fermeture de l'application */ }
            finally
            {
                _sending = false;
                Refresh();
            }
        };
    }

    public void Show(HeaterState? state, Palette palette)
    {
        _state = state;
        _palette = palette;
        Refresh();
    }

    private void Refresh()
    {
        var on = _state is not null && _read(_state);
        Button.IsEnabled = !_sending && _state is { IsOn: true };
        if (!_sending) Button.IsChecked = on;
        _status.Text = _sending ? "Envoi…" : _state is null ? "–" : on ? "Activé" : "Désactivé";
        _status.Foreground = on && !_sending ? _palette.Accent : Palette.Solid(0xC9C9C9);
        AutomationProperties.SetName(Button, $"{_name} : {_status.Text}");
    }
}
