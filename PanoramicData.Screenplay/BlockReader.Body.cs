namespace PanoramicData.Screenplay;

internal sealed partial class BlockReader
{
	private ScreenplayBlock ReadBodyBlock(ref int index, int to)
	{
		var first = index;
		var (form, value) = ReadLine(index);
		index++;
		var parts = new List<string> { value };
		if (form == FountainForm.Action)
		{
			// An explicit source newline is meaningful within an action paragraph.
			while (index < to && !FountainSyntax.IsBoundary(_lines[index].Text))
			{
				parts.Add(_lines[index++].Text.TrimEnd());
			}
		}
		else if (form == FountainForm.Lyric)
		{
			while (index < to && _lines[index].Text.TrimStart().StartsWith('~'))
			{
				parts.Add(_lines[index++].Text.Trim()[1..]);
			}
		}

		var joined = string.Join('\n', parts);
		var block = Block(BlockClassifier.KindOf(form, joined), form, first, index - 1, joined);
		return block.Kind is ScreenplayBlockKind.Entrance or ScreenplayBlockKind.Exit
			? block with { CharacterKeys = BlockClassifier.MovementKeys(joined) }
			: block;
	}

	private (FountainForm Form, string Text) ReadLine(int index)
	{
		var line = _lines[index].Text;
		var value = line.Trim();
		return value switch
		{
			_ when FountainSyntax.IsPageBreak(value) => (FountainForm.PageBreak, string.Empty),
			['!', ..] => (FountainForm.Action, value[1..]),
			['>', .., '<'] => (FountainForm.Centered, value[1..^1].Trim()),
			['>', ..] => (FountainForm.Transition, value[1..].Trim()),
			['~', ..] => (FountainForm.Lyric, value[1..]),
			_ when IsHeading(index, value) => (FountainForm.Heading, FountainSyntax.HeadingText(value)),
			_ when StartsBlock(index) && EndsBlock(index) && FountainSyntax.IsTransition(value) => (FountainForm.Transition, value),
			_ => (FountainForm.Action, line.TrimEnd())
		};
	}

	private bool IsHeading(int index, string value) => StartsBlock(index) && EndsBlock(index)
		&& (FountainSyntax.IsSceneHeading(value) || FountainSyntax.IsForcedHeading(value));
}
