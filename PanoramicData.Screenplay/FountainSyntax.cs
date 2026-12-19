using System.Text.RegularExpressions;

namespace PanoramicData.Screenplay;

/// <summary>The line tests Fountain's elements are recognised by.</summary>
internal static partial class FountainSyntax
{
	/// <summary>Whether a line ends a paragraph or a speech: it is blank, apart from the two spaces that keep a speech going, or it starts with <c>#</c>, <c>=</c>, <c>~</c> or <c>&gt;</c>.</summary>
	public static bool IsBoundary(string line) => (line != "  " && string.IsNullOrWhiteSpace(line))
		|| line.TrimStart() is ['#' or '=' or '~' or '>', ..];

	/// <summary>Whether a line is blank and so certainly separates blocks.</summary>
	public static bool IsBlank(string line) => line != "  " && string.IsNullOrWhiteSpace(line);

	/// <summary>Whether a trimmed line is a transition, such as <c>CUT TO:</c> or <c>FADE OUT.</c></summary>
	public static bool IsTransition(string value) =>
		!value.Any(char.IsLower) && (value.EndsWith("TO:", StringComparison.Ordinal)
			|| value is "FADE IN:" or "FADE OUT:" or "FADE OUT." or "CUT TO BLACK.");

	/// <summary>Whether a trimmed line is three or more <c>=</c> marks.</summary>
	public static bool IsPageBreak(string value) => value.Length >= 3 && value.All(static c => c == '=');

	/// <summary>Whether a trimmed line starts like a scene heading: <c>INT.</c>, <c>EXT.</c>, <c>EST.</c>, <c>I/E.</c>, <c>INT./EXT</c>, or <c>INT</c> or <c>EXT</c> and a space.</summary>
	public static bool IsSceneHeading(string value) => SceneHeading().IsMatch(value) || StageHeading().IsMatch(value);

	/// <summary>Whether a trimmed line is a forced scene heading: one leading <c>.</c>.</summary>
	public static bool IsForcedHeading(string value) => value.StartsWith('.') && !value.StartsWith("..", StringComparison.Ordinal);

	/// <summary>A scene heading's text: without its leading <c>.</c> marks or a trailing scene number such as <c>#1#</c>.</summary>
	public static string HeadingText(string value) => SceneNumber().Replace(value.TrimStart('.'), string.Empty).TrimEnd();

	/// <summary>Whether a cue is in capitals: a name, before any extension, with a capital, no small letters, and a letter or digit first.</summary>
	public static bool IsUpperCue(string cue)
	{
		var extension = cue.IndexOf('(');
		var name = extension < 0 ? cue : cue[..extension];
		return name.Any(char.IsUpper) && !name.Any(char.IsLower)
			&& char.IsLetterOrDigit(name[0]);
	}

	/// <summary>Whether a line is a title-page field, <c>Key: value</c>.</summary>
	public static Match TitleField(string line) => TitleFieldPattern().Match(line);

	/// <summary>The text without Fountain emphasis marks, for recognising words such as <c>ACT ONE</c>.</summary>
	public static string PlainText(string value) => Emphasis().Replace(value, string.Empty);

	[GeneratedRegex(@"^(?:INT[./]|EXT[./]|EST\.|I/E\.)(?:\s|/|[A-Z])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex SceneHeading();

	[GeneratedRegex(@"^(?:INT|EXT|EST|INT\.?/EXT|I/E)[.\s]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex StageHeading();

	[GeneratedRegex(@"\s+#[^#]+#\s*$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex SceneNumber();

	[GeneratedRegex(@"^([A-Za-z][\w /'-]*):\s*(.*)$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex TitleFieldPattern();

	[GeneratedRegex(@"[*_\\]", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Emphasis();
}
