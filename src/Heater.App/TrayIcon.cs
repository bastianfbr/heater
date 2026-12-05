using H.NotifyIcon;
using Heater.Core;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Heater.App;

/// <summary>Icône de zone de notification, colorée selon l'état.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly TaskbarIcon _icon;
    private Tone? _tone;

    public TrayIcon(Action toggle, Action quit)
    {
        var menu = new MenuFlyout();
        menu.Items.Add(new MenuFlyoutItem { Text = "Ouvrir", Command = Command(toggle) });
        menu.Items.Add(new MenuFlyoutItem { Text = "Quitter", Command = Command(quit) });
        _icon = new TaskbarIcon
        {
            ToolTipText = "Chauffage",
            NoLeftClickDelay = true,
            LeftClickCommand = Command(toggle),
            ContextFlyout = menu,
        };
        Show(null);
        _icon.ForceCreate(false);
    }

    public void Show(HeaterState? state)
    {
        var tone = state is null ? Tone.Off : StateText.ToneOf(state);
        _icon.ToolTipText = state is null ? "Chauffage : recherche…" : $"{state.Name} : {StateText.Status(state)}";
        if (tone == _tone) return;
        _tone = tone;
        var file = Path.Combine(AppContext.BaseDirectory, "Assets", $"{tone.ToString().ToLowerInvariant()}.ico");
        _icon.IconSource = new BitmapImage(new Uri(file));
    }

    private static XamlUICommand Command(Action action)
    {
        var command = new XamlUICommand();
        command.ExecuteRequested += (_, _) => action();
        return command;
    }

    public void Dispose() => _icon.Dispose();
}
