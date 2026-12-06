using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Heater.App;

/// <summary>Modes et réglages affichés comme témoins, sauf les tuiles passées en commande.</summary>
internal sealed class Indicators
{
    private readonly List<(HeaterMode Mode, string Name, Border Box, TextBlock Text)> _modes = [];
    private readonly List<(string Name, Func<HeaterState, bool> Read, Border Box, TextBlock Status)> _tiles = [];

    private readonly CommandTile? _oscillation;

    private readonly ModeButtons? _modeButtons;

    public Indicators(Grid modes, Grid tiles, CommandTile? oscillation = null, Func<Grid, ModeButtons>? modeButtons = null)
    {
        _oscillation = oscillation;
        _modeButtons = modeButtons?.Invoke(modes);
        foreach (var (mode, label, name) in _modeButtons is not null ? [] : new[]
        {
            (HeaterMode.AutoPlus, "Auto+", "Auto+"), (HeaterMode.Low, "Bas", "Chauffe basse"),
            (HeaterMode.Medium, "Moyen", "Chauffe moyenne"), (HeaterMode.High, "Fort", "Chauffe forte"),
            (HeaterMode.Ventilation, "Ventil.", "Ventilation"),
        })
        {
            var text = Centered(label);
            _modes.Add((mode, name, Add(modes, text), text));
        }

        foreach (var (name, read) in new (string, Func<HeaterState, bool>)[]
        {
            ("Oscillation", s => s.Oscillating), ("Verrou enfant", s => s.ChildLock), ("Bips sonores", s => s.Beep),
        })
        {
            if (oscillation is not null && tiles.Children.Count == 0)
            {
                Place(tiles, oscillation.Button);
                continue;
            }
            var status = Centered("–");
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(Centered(name));
            content.Children.Add(status);
            _tiles.Add((name, read, Add(tiles, content), status));
        }
    }

    public void Show(HeaterState? state, Palette palette)
    {
        foreach (var (mode, name, box, text) in _modes)
        {
            var active = state is { IsOn: true } && state.Mode == mode;
            box.Background = active ? palette.Accent : Palette.Solid(0x373737);
            text.Foreground = Palette.Solid(active ? 0x1A1A1A : 0xFFFFFF);
            AutomationProperties.SetName(text, active ? $"{name}, actif" : name);
        }
        _modeButtons?.Show(state, palette);
        _oscillation?.Show(state, palette);
        foreach (var (name, read, box, status) in _tiles)
        {
            var on = state is not null && read(state);
            box.Background = Palette.Solid(on ? 0x404040 : 0x2B2B2B);
            box.BorderBrush = on ? palette.Accent : Palette.Solid(0x454545);
            status.Text = state is null ? "–" : on ? "Activé" : "Désactivé";
            AutomationProperties.SetName(status, $"{name} : {status.Text}");
        }
    }

    internal static TextBlock Centered(string text) => new()
    {
        Text = text, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };

    private static Border Add(Grid grid, UIElement child)
    {
        var box = new Border { CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = child };
        Place(grid, box);
        return box;
    }

    private static void Place(Grid grid, FrameworkElement element)
    {
        Grid.SetColumn(element, grid.Children.Count);
        grid.Children.Add(element);
    }
}
