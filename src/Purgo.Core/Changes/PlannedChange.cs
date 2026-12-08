using System.Text.Json.Nodes;

namespace Purgo.Core.Changes;

/// <summary>
/// One change Purgo intends to make, exactly as the preview screen shows it.
/// Nothing happens until the person confirms the preview and the <see cref="ChangeEngine"/> applies it.
/// </summary>
/// <param name="Kind">Which handler applies it, e.g. "registry.value" (see <see cref="IChangeHandler.Kind"/>).</param>
/// <param name="Target">What is changed, in the handler's own format (e.g. registry root, key and value name).</param>
/// <param name="Desired">The state it will be set to, in the handler's own format.</param>
/// <param name="Title">Short plain-English name, e.g. "Turn off the advertising ID".</param>
/// <param name="Description">Plain-English sentence on what will happen.</param>
/// <param name="CanUndo">False only when Purgo can't put this back by itself.</param>
/// <param name="CannotUndoReason">Shown in the preview when <paramref name="CanUndo"/> is false.</param>
/// <param name="Group">Section it belongs to, e.g. "Apps" or "Privacy". Used for grouping in the preview and journal.</param>
public sealed record PlannedChange(
    string Kind,
    JsonObject Target,
    JsonObject Desired,
    string Title,
    string Description,
    bool CanUndo = true,
    string? CannotUndoReason = null,
    string Group = "Other");
