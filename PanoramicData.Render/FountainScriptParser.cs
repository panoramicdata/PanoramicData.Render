using PanoramicData.Screenplay;

namespace PanoramicData.Render;

/// <summary>
/// Reads Fountain through PanoramicData.Screenplay and keeps the elements the page builder lays out. Sections, synopses
/// and notes are outline only and are not printed.
/// </summary>
internal static class FountainScriptParser
{
	public static FountainScript Parse(string source, CancellationToken cancellationToken)
	{
		var document = ScreenplayDocument.Parse(source, cancellationToken);
		var title = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var field in document.TitlePage)
		{
			title[field.Key] = field.Value;
		}

		return new FountainScript(title, [.. document.Blocks.SelectMany(ToBlocks)]);
	}

	private static IEnumerable<FountainBlock> ToBlocks(ScreenplayBlock block) => block.Form switch
	{
		FountainForm.Action => [new(FountainBlockKind.Action, block.Text)],
		FountainForm.Heading => [new(FountainBlockKind.Scene, block.Text)],
		FountainForm.Dialogue => [new(FountainBlockKind.Dialogue, block.Cue!, [.. block.Lines.Select(static line => new FountainSpeechLine(line.Text, line.IsParenthetical))], block.IsDualDialogue)],
		FountainForm.Centered => [new(FountainBlockKind.Centered, block.Text)],
		FountainForm.Transition => [new(FountainBlockKind.Transition, block.Text)],
		FountainForm.PageBreak => [new(FountainBlockKind.PageBreak, string.Empty)],
		FountainForm.Lyric => block.Text.Split('\n').Select(static line => new FountainBlock(FountainBlockKind.Lyric, line)),
		_ => []
	};
}
