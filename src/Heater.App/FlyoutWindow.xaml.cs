using Heater.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Heater.App;

/// <summary>Volet C2. Sans moyen d'envoi (option --lecture-seule), il affiche et ne commande rien.</summary>
public sealed partial class FlyoutWindow : Window
{
    private readonly FlyoutPlacement _placement;
    private readonly Indicators _indicators;
    private readonly TargetControl? _target;
    private readonly PowerSwitch? _power;
    private DateTimeOffset _hiddenAt;

    public FlyoutWindow(Func<HeaterCommand, Task<CommandOutcome>>? send = null)
    {
        InitializeComponent();
        Title = "Chauffage";
        _placement = new FlyoutPlacement(this, width: 360, height: send is null ? 420 : 480); // le curseur gradué est plus haut
        var oscillation = send is null ? null
            : new CommandTile("Oscillation", s => s.Oscillating, HeaterCommand.Oscillation, send, text => FooterText.Text = text);
        if (send is not null)
        {
            FooterText.Text = "";
            _target = new TargetControl(TargetHost, TargetBar, TargetText, send, text => FooterText.Text = text);
            TargetLabel.Text = "Consigne";
            _power = new PowerSwitch(PowerHost, PowerText, send, text => FooterText.Text = text);
        }
        _indicators = new Indicators(Modes, Tiles, oscillation,
            send is null ? null : grid => new ModeButtons(grid, send, text => FooterText.Text = text));

        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated) Hide();
        };
        AppWindow.Closing += (_, e) => { e.Cancel = true; Hide(); };
        var escape = new KeyboardAccelerator { Key = VirtualKey.Escape };
        escape.Invoked += (_, e) => { e.Handled = true; Hide(); };
        Root.KeyboardAccelerators.Add(escape);
        Show((HeaterState?)null);
    }

    public void Toggle()
    {
        if (AppWindow.IsVisible) { Hide(); return; }
        // Le clic sur l'icône désactive d'abord le volet : ne pas le rouvrir aussitôt.
        if (DateTimeOffset.UtcNow - _hiddenAt < TimeSpan.FromMilliseconds(300)) return;
        _placement.ShowNearTray();
    }

    private void Hide()
    {
        if (!AppWindow.IsVisible) return;
        _hiddenAt = DateTimeOffset.UtcNow;
        AppWindow.Hide();
    }

    public void Show(HeaterState? state)
    {
        var tone = state is null ? Tone.Off : StateText.ToneOf(state);
        var palette = Palette.For(tone);
        NameText.Text = state?.Name ?? "Chauffage";
        LinkText.Text = state is null ? "Recherche sur le réseau…" : $"Mis à jour à {DateTime.Now:HH:mm:ss}";
        PowerText.Text = state is null ? "" : state.IsOn ? "Allumé" : "Éteint";
        _power?.Show(state, palette);
        RoomText.Text = state is null ? "–" : $"{state.RoomTemperature:0.0}°";
        StatusText.Text = state is null ? "Hors de portée" : StateText.Status(state);
        StatusText.Foreground = palette.Accent;
        Card.Background = palette.Tint;
        Card.BorderBrush = palette.Edge;
        if (_target is null)
        {
            TargetText.Text = state is null ? "–" : $"{state.TargetTemperature} °C";
            TargetBar.Value = state?.TargetTemperature ?? 1;
            TargetBar.Foreground = palette.Accent;
        }
        else _target.Show(state, palette);
        TimerText.Text = state is null ? "" : $"Minuterie : {StateText.Timer(state)}";
        _indicators.Show(state, palette);
    }
}
