using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Heater.App;

/// <summary>
/// Graduations sous le curseur de consigne : un trait par degré, cliquable. Le cran choisi
/// est plus grand et prend la couleur d'accent ; 15, 20, 25 et 30 portent leur chiffre.
/// </summary>
internal sealed class TickRow
{
    private const double ThumbWidth = 20;

    private readonly int _lowest, _highest;
    private readonly Canvas _canvas = new() { Height = 34 };
    private readonly List<(int Value, Button Button, Border Tick, TextBlock Label)> _items = [];

    public Canvas Element => _canvas;

    public TickRow(int lowest, int highest, Action<int> pick)
    {
        (_lowest, _highest) = (lowest, highest);
        for (var value = lowest; value <= highest; value++)
        {
            var v = value;
            var tick = new Border { HorizontalAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(1) };
            var label = new TextBlock { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.NoWrap };
            var content = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
            content.Children.Add(tick);
            content.Children.Add(label);
            var button = new Button
            {
                Width = 20, Height = 34, Padding = new Thickness(0), BorderThickness = new Thickness(0),
                Background = new SolidColorBrush(Colors.Transparent), IsTabStop = false, Content = content,
            };
            AutomationProperties.SetName(button, $"{v} °C");
            button.Click += (_, _) => pick(v);
            _items.Add((v, button, tick, label));
            _canvas.Children.Add(button);
        }
        _canvas.SizeChanged += (_, _) => Place();
    }

    /// <summary>Les graduations suivent le centre de la poignée du curseur.</summary>
    private void Place()
    {
        var span = Math.Max(0, _canvas.ActualWidth - ThumbWidth);
        foreach (var (value, button, _, _) in _items)
            Canvas.SetLeft(button, ThumbWidth / 2 + span * (value - _lowest) / (_highest - _lowest) - button.Width / 2);
    }

    public void Show(int? selected, bool enabled, Brush accent)
    {
        foreach (var (value, button, tick, label) in _items)
        {
            var chosen = value == selected;
            var major = value % 5 == 0;
            tick.Width = chosen ? 3 : 2;
            tick.Height = chosen ? 14 : major ? 11 : 8;
            tick.Background = chosen ? accent : Palette.Solid(0xA0A0A0);
            label.Text = chosen || major ? value.ToString() : "";
            label.Foreground = chosen ? accent : Palette.Solid(0xC5C5C5);
            label.FontWeight = chosen ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
            button.IsEnabled = enabled;
        }
    }
}
