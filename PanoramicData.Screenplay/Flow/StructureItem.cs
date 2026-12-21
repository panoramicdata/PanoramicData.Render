namespace PanoramicData.Screenplay;

/// <summary>An item of the structure menu.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Letter">The letter that writes it.</param>
/// <param name="Label">The label shown in the menu, such as <c>End of act</c> or <c>Scene 3</c>.</param>
/// <param name="Text">The Fountain it writes, in the PanoramicData.Render dialect, such as <c>&gt;END OF ACT ONE&lt;</c>.</param>
/// <param name="Reopens">Whether the menu opens again after it, at a new block, to offer what comes next.</param>
public sealed record StructureItem(StructureKind Kind, string Letter, string Label, string Text, bool Reopens);
