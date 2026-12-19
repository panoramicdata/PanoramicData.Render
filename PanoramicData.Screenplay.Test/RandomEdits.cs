namespace PanoramicData.Screenplay.Test;

/// <summary>Random edits of a script, of the kinds a writer makes: typing, deleting, new lines and pasted Fountain.</summary>
internal static class RandomEdits
{
	private static readonly string[] _snippets =
	[
		"a", "A", " ", "\n", "\n\n", "\r\n", "SAM\n", "(aside)\n", ".SCENE 3\n\n", "# Act\n", "## Scene\n", "= beat\n", "~la la\n",
		">INTERVAL<", ">", "<", "!", "@", "^", "===", "[[", "]]", "/*", "*/", "INT. ", "CUT TO:", "Enter ANA.", "ANA exits.", "Title: X\n", "  \n"
	];

	public static TextChange Change(TestRandom random, string source)
	{
		var start = random.Next(source.Length + 1);
		var length = random.Next(3) == 0 ? 0 : random.Next(Math.Min(source.Length - start, 30) + 1);
		var text = random.Next(4) == 0 ? string.Empty : _snippets[random.Next(_snippets.Length)];
		return new TextChange(start, length, text);
	}

	public static List<TextChange> Changes(TestRandom random, string source, int count)
	{
		var changes = new List<TextChange>();
		var text = source;
		for (var index = 0; index < count; index++)
		{
			var change = Change(random, text);
			changes.Add(change);
			text = change.Apply(text);
		}

		return changes;
	}
}
