namespace PanoramicData.Screenplay;

/// <summary>
/// Reads the blocks of a run of body lines. A run that starts after a blank line, or at the body's start, and ends at a
/// blank line, or at the end, reads exactly as it does within the whole script, which is what lets a change re-read only
/// the blocks it touched.
/// </summary>
internal sealed partial class BlockReader(SourceText text, CancellationToken cancellationToken)
{
	private readonly IReadOnlyList<SourceLine> _lines = text.Lines;

	public List<ScreenplayBlock> Read(int from, int to)
	{
		var blocks = new List<ScreenplayBlock>();
		var index = from;
		while (index < to)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (ReadOutline(ref index, blocks) || ReadDialogue(ref index, blocks))
			{
				continue;
			}

			blocks.Add(ReadBodyBlock(ref index, to));
		}

		return blocks;
	}

	// A blank line, a note on a line of its own, a section or a synopsis: each is one line.
	private bool ReadOutline(ref int index, List<ScreenplayBlock> blocks)
	{
		var trimmed = _lines[index].Text.Trim();
		if (trimmed.Length > 0 && trimmed[0] != '#' && (trimmed[0] != '=' || FountainSyntax.IsPageBreak(trimmed)))
		{
			return false;
		}

		var block = trimmed.Length == 0 ? Note(index) : Outline(index, trimmed);
		if (block is not null)
		{
			blocks.Add(block);
		}

		index++;
		return true;
	}

	private ScreenplayBlock? Note(int index)
	{
		var note = text.WholeLineNote(_lines[index]);
		return note is { } range
			? Block(ScreenplayBlockKind.Note, FountainForm.Note, index, index, text.Source.Substring(range.Start + 2, range.Length - 4).Trim())
			: null;
	}

	private ScreenplayBlock? Outline(int index, string trimmed)
	{
		if (trimmed[0] == '=')
		{
			return trimmed.Length > 1 ? Block(ScreenplayBlockKind.Note, FountainForm.Synopsis, index, index, trimmed[1..].Trim()) : null;
		}

		var depth = trimmed.TakeWhile(static c => c == '#').Count();
		var kind = depth == 1 ? ScreenplayBlockKind.Act : ScreenplayBlockKind.Scene;
		return Block(kind, FountainForm.Section, index, index, trimmed[depth..].Trim()) with { SectionDepth = depth };
	}

	private ScreenplayBlock Block(ScreenplayBlockKind kind, FountainForm form, int first, int last, string value) => new()
	{
		Kind = kind,
		Form = form,
		Range = new TextRange(_lines[first].Start, _lines[last].End - _lines[first].Start),
		Text = value
	};

	private bool StartsBlock(int index) => index == 0 || FountainSyntax.IsBoundary(_lines[index - 1].Text);

	private bool EndsBlock(int index) => index == _lines.Count - 1 || FountainSyntax.IsBoundary(_lines[index + 1].Text);
}
