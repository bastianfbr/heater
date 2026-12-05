using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using WinRT.Interop;

namespace Heater.App;

/// <summary>Fenêtre sans titre, posée en bas à droite de l'écran où se trouve le pointeur.</summary>
internal sealed class FlyoutPlacement
{
    private const int Margin = 12;
    private readonly Window _window;
    private readonly nint _handle;
    private readonly int _width, _height;

    public FlyoutPlacement(Window window, int width, int height)
    {
        (_window, _width, _height) = (window, width, height);
        _handle = WindowNative.GetWindowHandle(window);
        var presenter = OverlappedPresenter.CreateForContextMenu();
        presenter.IsAlwaysOnTop = true;
        window.AppWindow.SetPresenter(presenter);
        window.AppWindow.IsShownInSwitchers = false;
    }

    public void ShowNearTray()
    {
        GetCursorPos(out var cursor);
        var area = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea;
        // Déplacer d'abord, pour que l'échelle lue soit celle du bon écran.
        _window.AppWindow.Move(new PointInt32(area.X, area.Y));
        var scale = GetDpiForWindow(_handle) / 96.0;
        int w = (int)(_width * scale), h = (int)(_height * scale), m = (int)(Margin * scale);
        _window.AppWindow.MoveAndResize(new RectInt32(area.X + area.Width - w - m, area.Y + area.Height - h - m, w, h));
        _window.AppWindow.Show();
        _window.Activate();
        SetForegroundWindow(_handle);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);
}
