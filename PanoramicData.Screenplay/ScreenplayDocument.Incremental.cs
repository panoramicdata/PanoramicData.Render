namespace PanoramicData.Screenplay;

public sealed partial class ScreenplayDocument
{
	// Re-reads the run of lines from the blank line before the first changed line to the blank line after the last.
	// Blocks never cross a blank line, so the blocks outside the run are the old ones, moved by the change in length.
	private ScreenplayDocument ApplyIncrementally(SourceText text)
	{
		var title = TitlePageReader.Read(text.Lines);
		var (first, oldEnd, newEnd) = ChangedLines(text);
		if (title.BodyStart != Title.BodyStart || first <= title.BodyStart)
		{
			return Reparse(text.Source);
		}

		var from = first;
		while (from > title.BodyStart && !FountainSyntax.IsBlank(text.Lines[from - 1].Text))
		{
			from--;
		}

		var to = newEnd;
		while (to < text.Lines.Count && !FountainSyntax.IsBlank(text.Lines[to].Text))
		{
			to++;
		}

		var oldTo = to - newEnd + oldEnd;
		var before = FirstBlockFrom(Offset(Text, from));
		var after = FirstBlockFrom(Offset(Text, oldTo));
		var assigner = new BlockIdAssigner(Source, text.Source, NextBlockId);
		var run = assigner.Assign([.. Blocks.Take(after).Skip(before)], new BlockReader(text, CancellationToken.None).Read(from, to));
		var shift = text.Source.Length - Source.Length;
		var blocks = new List<ScreenplayBlock>(Blocks.Count + run.Count - (after - before));
		blocks.AddRange(Blocks.Take(before));
		blocks.AddRange(run);
		blocks.AddRange(Blocks.Skip(after).Select(block => block with { Range = block.Range with { Start = block.Range.Start + shift } }));
		return new ScreenplayDocument(text, title, blocks, assigner.NextId);
	}

	// The first line that differs, and the end of the differing lines in the old and new sources.
	private (int First, int OldEnd, int NewEnd) ChangedLines(SourceText text)
	{
		var first = 0;
		while (first < Text.Lines.Count && first < text.Lines.Count && SameLineAt(text, first, first, 0))
		{
			first++;
		}

		var shift = text.Source.Length - Source.Length;
		var last = 0;
		while (last < Text.Lines.Count - first && last < text.Lines.Count - first
			&& SameLineAt(text, Text.Lines.Count - last - 1, text.Lines.Count - last - 1, shift))
		{
			last++;
		}

		return (first, Text.Lines.Count - last, text.Lines.Count - last);
	}

	// Whether an old line and a new one hold the same characters, the new one moved by the shift given.
	private bool SameLineAt(SourceText text, int oldLine, int newLine, int shift) =>
		Text.Lines[oldLine].Start + shift == text.Lines[newLine].Start
		&& SourceText.SameLine(Text, Text.Lines[oldLine], text, text.Lines[newLine]);

	private static int Offset(SourceText text, int line) => line < text.Lines.Count ? text.Lines[line].Start : text.Source.Length + 1;

	private int FirstBlockFrom(int offset)
	{
		int low = 0, high = Blocks.Count;
		while (low < high)
		{
			var middle = (low + high) / 2;
			if (Blocks[middle].Range.Start < offset)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}

		return low;
	}
}
