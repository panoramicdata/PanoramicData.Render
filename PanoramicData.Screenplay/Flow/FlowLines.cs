using System.Text.RegularExpressions;

namespace PanoramicData.Screenplay;

/// <summary>
/// The line tests of the flow grammar. They are deliberately simple, so that the JavaScript module can do exactly the
/// same: each paragraph is read from its own lines only.
/// </summary>
internal static partial class FlowLines
{
	private static readonly string[] _everyone = ["THEY", "THEY ALL", "ALL", "EVERYONE", "OMNES"];

	/// <summary>Reads the paragraphs of a text: runs of lines that are not blank.</summary>
	public static List<FlowParagraph> Paragraphs(string text)
	{
		var paragraphs = new List<FlowParagraph>();
		var lines = new List<string>();
		var start = 0;
		var offset = 0;
		foreach (var line in text.Split('\n'))
		{
			if (line.Trim().Length == 0)
			{
				Flush(paragraphs, lines, start);
			}
			else
			{
				start = lines.Count == 0 ? offset : start;
				lines.Add(line.Trim());
			}

			offset += line.Length + 1;
		}

		Flush(paragraphs, lines, start);
		return paragraphs;
	}

	/// <summary>Whether a trimmed line is one element on its own: a heading, centred text, a section or a page break.</summary>
	public static bool IsStructural(string line) =>
		IsHeading(line) || IsCentred(line) || line.StartsWith('#') || (line.Length >= 3 && line.All(static c => c == '='));

	private static void Flush(List<FlowParagraph> paragraphs, List<string> lines, int start)
	{
		if (lines.Count > 0)
		{
			paragraphs.Add(Classify(start, lines));
			lines.Clear();
		}
	}

	private static FlowParagraph Classify(int start, List<string> lines)
	{
		var structure = StructureKind(lines[0]);
		if (structure != FlowParagraphKind.Other)
		{
			return new FlowParagraph(start, structure, null, [], 0);
		}

		var cue = lines.Count > 1 ? Cue(lines[0]) : null;
		if (cue is not null)
		{
			return new FlowParagraph(start, FlowParagraphKind.Speech, cue, [], lines.Skip(1).Count(static line => !(line.StartsWith('(') && line.EndsWith(')'))));
		}

		return lines.Count == 1 ? Movement(start, lines[0]) : new FlowParagraph(start, FlowParagraphKind.Other, null, [], 0);
	}

	private static FlowParagraphKind StructureKind(string line)
	{
		if (IsCentred(line))
		{
			return CentredKind(Emphasis().Replace(line[1..^1], string.Empty).Trim().ToUpperInvariant());
		}

		if (line.StartsWith("##", StringComparison.Ordinal) || IsHeading(line))
		{
			return FlowParagraphKind.Scene;
		}

		return line.StartsWith('#') ? FlowParagraphKind.Act : FlowParagraphKind.Other;
	}

	private static FlowParagraphKind CentredKind(string words) => words switch
	{
		"INTERVAL" or "INTERMISSION" => FlowParagraphKind.Interval,
		"CURTAIN" => FlowParagraphKind.Curtain,
		"THE END" => FlowParagraphKind.End,
		_ when ActHeading().IsMatch(words) => FlowParagraphKind.Act,
		_ when words.StartsWith("END OF ACT", StringComparison.Ordinal) => FlowParagraphKind.ActEnd,
		_ when words.StartsWith("END OF ", StringComparison.Ordinal) => FlowParagraphKind.SceneEnd,
		_ => FlowParagraphKind.Other
	};

	private static bool IsCentred(string line) => line.Length >= 2 && line.StartsWith('>') && line.EndsWith('<');

	private static bool IsHeading(string line) =>
		(line.Length > 1 && line.StartsWith('.') && line[1] != '.') || SceneHeading().IsMatch(line);

	// A cue in capitals, or forced with @, with any extension and dual-dialogue mark taken off.
	private static string? Cue(string line)
	{
		var cue = line.EndsWith('^') ? line[..^1].TrimEnd() : line;
		var forced = cue.StartsWith('@');
		cue = forced ? cue[1..] : cue;
		var bracket = cue.IndexOf('(');
		var name = (bracket >= 0 ? cue[..bracket] : cue).Trim();
		if (name.Length == 0 || (!forced && !IsUpperCue(name, line)))
		{
			return null;
		}

		return name;
	}

	private static bool IsUpperCue(string name, string line) =>
		name.Any(char.IsUpper) && !name.Any(char.IsLower) && char.IsLetterOrDigit(name[0])
			&& !IsStructural(line) && !line.EndsWith("TO:", StringComparison.Ordinal);

	private static FlowParagraph Movement(int start, string line)
	{
		var match = Classic().Match(line);
		match = match.Success ? match : Modern().Match(line);
		if (!match.Success)
		{
			return new FlowParagraph(start, FlowParagraphKind.Other, null, [], 0);
		}

		var names = match.Groups["names"];
		var everyone = !names.Success || _everyone.Contains(CharacterKeys.Of(names.Value));
		var list = everyone ? [] : Separator().Split(names.Value.Trim());
		if (list.Any(static name => name.Any(char.IsLower)))
		{
			return new FlowParagraph(start, FlowParagraphKind.Other, null, [], 0);
		}

		var kind = match.Groups["enter"].Success ? FlowParagraphKind.Entrance : FlowParagraphKind.Exit;
		return new FlowParagraph(start, kind, null, list, 0);
	}

	[GeneratedRegex(@"^(?:ACT\s+(?:\d+|[IVXLCDM]+|[A-Z]+(?:[ -][A-Z]+)?))$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex ActHeading();

	[GeneratedRegex(@"^(?:INT|EXT|EST|INT\.?/EXT|I/E)[.\s]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex SceneHeading();

	[GeneratedRegex(@"^(?:(?<enter>Enter)|Exit|Exeunt)(?:\s+(?<names>[^.]+?))?\.?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Classic();

	[GeneratedRegex(@"^(?<names>[^.]+?)\s+(?:(?<enter>enters?)|exits?)\.?$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Modern();

	[GeneratedRegex(@"\s*,\s*(?:and\s+)?|\s+and\s+|\s*&\s*", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Separator();

	[GeneratedRegex(@"[*_\\]", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Emphasis();
}
