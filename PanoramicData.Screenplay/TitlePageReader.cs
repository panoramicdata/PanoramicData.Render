namespace PanoramicData.Screenplay;

/// <summary>
/// Reads a Fountain title page: <c>Key: value</c> lines from the first line to the first empty one, with indented
/// continuation lines. Any key is accepted on the first line; after blank lines, only a key a title page is known to
/// have, such as <c>Title</c> or <c>Author</c>.
/// </summary>
internal static class TitlePageReader
{
	private static readonly string[] _knownKeys = ["title", "credit", "author", "authors", "source", "draft date", "date", "contact", "copyright", "notes"];

	public static ParsedTitle Read(IReadOnlyList<SourceLine> lines)
	{
		var first = FirstLine(lines);
		var fields = new List<TitlePageField>();
		var index = first;
		while (index < lines.Count && lines[index].Text.Length > 0)
		{
			var line = lines[index].Text;
			if (fields.Count > 0 && IsContinuation(line))
			{
				var last = fields[^1];
				fields[^1] = last with { Value = last.Value.Length == 0 ? line.Trim() : $"{last.Value}\n{line.Trim()}" };
			}
			else if (Field(line, index) is { } field)
			{
				fields.Add(field);
			}
			else
			{
				break;
			}

			index++;
		}

		return fields.Count == 0
			? new ParsedTitle([], null, 0)
			: new ParsedTitle(fields, new TextRange(lines[first].Start, lines[index - 1].End - lines[first].Start), index);
	}

	// The first line, or the first after blank lines when it holds a known key.
	private static int FirstLine(IReadOnlyList<SourceLine> lines)
	{
		if (!string.IsNullOrWhiteSpace(lines[0].Text))
		{
			return 0;
		}

		var index = 1;
		while (index < lines.Count && string.IsNullOrWhiteSpace(lines[index].Text))
		{
			index++;
		}

		return index < lines.Count && IsKnownKey(lines[index].Text) ? index : 0;
	}

	private static bool IsKnownKey(string line)
	{
		var match = FountainSyntax.TitleField(line);
		return match.Success && _knownKeys.Contains(match.Groups[1].Value.Trim().ToLowerInvariant());
	}

	private static bool IsContinuation(string line) => line.StartsWith('\t') || line.StartsWith("   ", StringComparison.Ordinal);

	// In a script with no title page, an initial transition is a body element.
	private static TitlePageField? Field(string line, int index)
	{
		var match = FountainSyntax.TitleField(line);
		return match.Success && (index != 0 || !FountainSyntax.IsTransition(line.Trim()))
			? new TitlePageField(match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim())
			: null;
	}
}
