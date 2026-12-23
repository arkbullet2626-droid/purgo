using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Purgo.App.Controls;

/// <summary>
/// An Expander's clickable header is a ToggleButton inside its template, and with a custom header layout
/// screen readers announce it as just "button". This copies the Expander's AutomationProperties.Name onto
/// that header button. Set controls:ExpanderA11y.NameHeader="True" on an Expander to use it.
/// </summary>
public static class ExpanderA11y
{
    public static readonly DependencyProperty NameHeaderProperty = DependencyProperty.RegisterAttached(
        "NameHeader", typeof(bool), typeof(ExpanderA11y), new PropertyMetadata(false, OnChanged));

    public static bool GetNameHeader(DependencyObject o) => (bool)o.GetValue(NameHeaderProperty);
    public static void SetNameHeader(DependencyObject o, bool value) => o.SetValue(NameHeaderProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Expander x && e.NewValue is true)
        {
            x.Loaded += (_, _) => Apply(x);
            x.RegisterPropertyChangedCallback(AutomationProperties.NameProperty, (_, _) => Apply(x));
        }
    }

    private static void Apply(Expander x)
    {
        var name = AutomationProperties.GetName(x);
        if (string.IsNullOrWhiteSpace(name)) return;
        if (Find(x) is ToggleButton header) AutomationProperties.SetName(header, name);
    }

    private static ToggleButton? Find(DependencyObject o)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
        {
            var c = VisualTreeHelper.GetChild(o, i);
            if (c is ToggleButton t && t.Name == "ExpanderHeader") return t;
            if (c is Expander) continue; // don't reach into nested expanders
            if (Find(c) is ToggleButton found) return found;
        }
        return null;
    }
}
