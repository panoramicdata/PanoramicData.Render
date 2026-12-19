using System.Text;

namespace PanoramicData.Screenplay;

/// <summary>
/// A source split into the lines the parser reads. Leading byte-order marks are skipped, the boneyard (<c>/* */</c>,
/// to the end of the source when it is not closed) and notes (<c>[[ ]]</c>) are left out, and every line ending that
/// <see cref="string.ReplaceLineEndings()"/> knows ends a line, unless it lies in a boneyard or a note, in which case
/// the lines on either side join.
/// </summary>
internal sealed class SourceText
{
	private const byte _boneyard = 1;
	private const byte _note = 2;

	internal SourceText(string source, IReadOnlyList<SourceLine> lines, IReadOnlyList<TextRange> notes)
	{
		Source = source;
		Lines = lines;
		Notes = notes;
	}

	public string Source { get; }

	public IReadOnlyList<SourceLine> Lines { get; }

	/// <summary>Each note's range, brackets included, in source order.</summary>
	public IReadOnlyList<TextRange> Notes { get; }

	public static SourceText Read(string source)
	{
		var mask = new byte[source.Length];
		var start = 0;
		while (start < source.Length && source[start] == '\uFEFF')
		{
			start++;
		}

		MaskBoneyards(source, start, mask);
		var notes = MaskNotes(source, start, mask);
		return new SourceText(source, SplitLines(source, start, mask), notes);
	}

	/// <summary>Whether two lines, each of its own source, read the same and hold the same characters.</summary>
	public static bool SameLine(SourceText first, SourceLine a, SourceText second, SourceLine b) =>
		a.Length == b.Length
		&& string.Equals(a.Text, b.Text, StringComparison.Ordinal)
		&& string.CompareOrdinal(first.Source, a.Start, second.Source, b.Start, a.Length) == 0;

	/// <summary>The note that is all of a line, apart from white space, if there is one.</summary>
	public TextRange? WholeLineNote(SourceLine line)
	{
		var first = line.Start;
		while (first < line.End && char.IsWhiteSpace(Source[first]))
		{
			first++;
		}

		var end = line.End;
		while (end > first && char.IsWhiteSpace(Source[end - 1]))
		{
			end--;
		}

		var index = LowerBound(first);
		return index < Notes.Count && Notes[index].Start == first && Notes[index].End == end ? Notes[index] : null;
	}

	private int LowerBound(int start)
	{
		int low = 0, high = Notes.Count;
		while (low < high)
		{
			var middle = (low + high) / 2;
			if (Notes[middle].Start < start)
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

	private static void MaskBoneyards(string source, int start, byte[] mask)
	{
		var open = source.IndexOf("/*", start, StringComparison.Ordinal);
		while (open >= 0)
		{
			var close = source.IndexOf("*/", open + 2, StringComparison.Ordinal);
			var end = close < 0 ? source.Length : close + 2;
			mask.AsSpan(open, end - open).Fill(_boneyard);
			open = end < source.Length ? source.IndexOf("/*", end, StringComparison.Ordinal) : -1;
		}
	}

	// Notes are found in the text the boneyard leaves, so "[" "/* */" "[" opens one.
	private static List<TextRange> MaskNotes(string source, int start, byte[] mask)
	{
		var notes = new List<TextRange>();
		var open = FindPair(source, mask, start, '[');
		while (open.First >= 0)
		{
			var (closeFirst, closeSecond) = FindPair(source, mask, open.Second + 1, ']');
			if (closeFirst < 0)
			{
				break;
			}

			var end = closeSecond + 1;
			for (var index = open.First; index < end; index++)
			{
				mask[index] = mask[index] == 0 ? _note : mask[index];
			}

			notes.Add(new TextRange(open.First, end - open.First));
			open = FindPair(source, mask, end, '[');
		}

		return notes;
	}

	// The next two characters, with only boneyard between them, that are both the one given.
	private static (int First, int Second) FindPair(string source, byte[] mask, int from, char value)
	{
		var previous = -1;
		for (var index = from; index < source.Length; index++)
		{
			if (mask[index] != 0)
			{
				continue;
			}

			if (source[index] == value && previous >= 0)
			{
				return (previous, index);
			}

			previous = source[index] == value ? index : -1;
		}

		return (-1, -1);
	}

	private static List<SourceLine> SplitLines(string source, int start, byte[] mask)
	{
		var lines = new List<SourceLine>();
		var lineStart = start;
		var index = start;
		while (index < source.Length)
		{
			var ending = mask[index] == 0 ? EndingLength(source, index) : 0;
			if (ending == 0)
			{
				index++;
				continue;
			}

			lines.Add(Line(source, mask, lineStart, index));
			index += ending;
			lineStart = index;
		}

		lines.Add(Line(source, mask, lineStart, source.Length));
		return lines;
	}

	private static int EndingLength(string source, int index) => source[index] switch
	{
		'\r' => index + 1 < source.Length && source[index + 1] == '\n' ? 2 : 1,
		'\n' or '\f' or '\u0085' or '\u2028' or '\u2029' => 1,
		_ => 0
	};

	private static SourceLine Line(string source, byte[] mask, int start, int end)
	{
		var span = mask.AsSpan(start, end - start);
		if (!span.ContainsAnyExcept((byte)0))
		{
			return new SourceLine(start, end - start, source[start..end]);
		}

		var text = new StringBuilder(end - start);
		for (var index = start; index < end; index++)
		{
			if (mask[index] == 0)
			{
				text.Append(source[index]);
			}
		}

		return new SourceLine(start, end - start, text.ToString());
	}
}
