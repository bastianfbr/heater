using Heater.Core;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Heater.App;

/// <summary>Couleurs de docs/design.md.</summary>
internal sealed record Palette(Brush Accent, Brush Tint, Brush Edge)
{
    public static Palette For(Tone tone) => tone switch
    {
        Tone.Heating => Of(0xFF8C42, 0x37281F, 0x63422D),
        Tone.Ventilation => Of(0x4CC2FF, 0x1F2E38, 0x2F4F63),
        Tone.Idle => Of(0xC9C9C9, 0x333333, 0x454545),
        _ => Of(0x9A9A9A, 0x333333, 0x454545),
    };

    public static SolidColorBrush Solid(int rgb) =>
        new(Color.FromArgb(Colors.Black.A, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

    private static Palette Of(int accent, int tint, int edge) => new(Solid(accent), Solid(tint), Solid(edge));
}
