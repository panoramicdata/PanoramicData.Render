namespace PanoramicData.Screenplay;

/// <summary>A run of non-blank lines, as the flow grammar reads it.</summary>
/// <param name="Start">The offset of its first character.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Name">A speech's speaker, as written in the cue.</param>
/// <param name="Names">The characters an entrance or exit names, as written; empty when it means everyone.</param>
/// <param name="LineCount">A speech's lines, not counting parentheticals.</param>
internal sealed record FlowParagraph(int Start, FlowParagraphKind Kind, string? Name, IReadOnlyList<string> Names, int LineCount)
{
	public bool IsHeading => Kind is FlowParagraphKind.Act or FlowParagraphKind.Scene;
}
