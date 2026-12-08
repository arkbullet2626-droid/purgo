namespace Purgo.App.ViewModels;

/// <summary>One entry in the sidebar.</summary>
/// <param name="Glyph">Segoe Fluent Icons code point.</param>
/// <param name="ComingIn">For pages not built yet: which milestone brings them.</param>
public sealed record NavItem(
    string Key,
    string Label,
    string Glyph,
    Type PageType,
    string Description = "",
    string? ComingIn = null,
    IReadOnlyList<string>? Plans = null);
