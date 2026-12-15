using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace Purgo.App.Controls;

/// <summary>
/// Purgo's "bubble" icon: a Fluent glyph inside a soft circle tinted with the icon's own colour,
/// with a faint ring around it. Decorative, so screen readers skip it (the label next to it is read instead).
/// </summary>
public sealed partial class BubbleIcon : Grid
{
    private readonly Ellipse _fill = new();
    private readonly Ellipse _ring = new() { StrokeThickness = 1 };
    private readonly FontIcon _icon = new();

    public BubbleIcon()
    {
        Children.Add(_fill);
        Children.Add(_ring);
        Children.Add(_icon);
        _icon.HorizontalAlignment = HorizontalAlignment.Center;
        _icon.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetAccessibilityView(this, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        Apply();
    }

    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(BubbleIcon), new PropertyMetadata("", (d, _) => ((BubbleIcon)d).Apply()));

    /// <summary>Colour as "#RRGGBB". Defaults to Purgo violet.</summary>
    public static readonly DependencyProperty ColorHexProperty = DependencyProperty.Register(
        nameof(ColorHex), typeof(string), typeof(BubbleIcon), new PropertyMetadata("#9D85FF", (d, _) => ((BubbleIcon)d).Apply()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(BubbleIcon), new PropertyMetadata(34.0, (d, _) => ((BubbleIcon)d).Apply()));

    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public string ColorHex { get => (string)GetValue(ColorHexProperty); set => SetValue(ColorHexProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    private void Apply()
    {
        var c = Parse(ColorHex);
        Width = Height = Size;
        _fill.Fill = new SolidColorBrush(Color.FromArgb(0x33, c.R, c.G, c.B));
        _ring.Stroke = new SolidColorBrush(Color.FromArgb(0x55, c.R, c.G, c.B));
        _icon.Glyph = Glyph ?? "";
        _icon.FontSize = Math.Round(Size * 0.47);
        _icon.Foreground = new SolidColorBrush(c);
    }

    private static Color Parse(string? hex)
    {
        hex = (hex ?? "").TrimStart('#');
        if (hex.Length == 6 && uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var v))
            return Color.FromArgb(0xFF, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
        return Colors.MediumPurple;
    }
}
