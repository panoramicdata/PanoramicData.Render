namespace PanoramicData.Screenplay;

/// <summary>Where the caret is in the play's structure, from the acts, scenes and endings before it.</summary>
/// <param name="Acts">The act headings so far.</param>
/// <param name="Scenes">The scene headings since the last act heading.</param>
/// <param name="Last">The last act, scene or ending before the caret; <see cref="FlowParagraphKind.Other"/> when there is none.</param>
/// <param name="SceneHasContent">Whether anything follows the last scene heading.</param>
/// <param name="ActEnded">Whether the current act has been ended.</param>
internal sealed record StructurePosition(int Acts, int Scenes, FlowParagraphKind Last, bool SceneHasContent, bool ActEnded)
{
	public static StructurePosition Read(IEnumerable<FlowParagraph> before) =>
		before.Aggregate(new StructurePosition(0, 0, FlowParagraphKind.Other, false, false), static (position, paragraph) => position.After(paragraph));

	private StructurePosition After(FlowParagraph paragraph) => paragraph.Kind switch
	{
		FlowParagraphKind.Act => new StructurePosition(Acts + 1, 0, FlowParagraphKind.Act, false, false),
		FlowParagraphKind.Scene => this with { Scenes = Scenes + 1, Last = FlowParagraphKind.Scene, SceneHasContent = false },
		FlowParagraphKind.ActEnd => this with { Last = FlowParagraphKind.ActEnd, ActEnded = true },
		FlowParagraphKind.SceneEnd or FlowParagraphKind.Interval or FlowParagraphKind.Curtain or FlowParagraphKind.End => this with { Last = paragraph.Kind },
		_ => Last == FlowParagraphKind.Scene ? this with { SceneHasContent = true } : this
	};
}
