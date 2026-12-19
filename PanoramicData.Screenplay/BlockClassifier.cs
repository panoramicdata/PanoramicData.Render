using System.Text.RegularExpressions;

namespace PanoramicData.Screenplay;

/// <summary>Decides what a block is from its Fountain syntax and its words.</summary>
internal static partial class BlockClassifier
{
	private static readonly string[] _everyone = ["THEY", "THEY ALL", "ALL", "EVERYONE", "OMNES"];

	public static ScreenplayBlockKind KindOf(FountainForm form, string text) => form switch
	{
		FountainForm.Centered => CenteredKind(text),
		FountainForm.Lyric => ScreenplayBlockKind.Song,
		FountainForm.PageBreak => ScreenplayBlockKind.PageBreak,
		FountainForm.Heading => ScreenplayBlockKind.Scene,
		FountainForm.Action => MovementKind(text),
		_ => ScreenplayBlockKind.Direction
	};

	/// <summary>Whether centred text is an act heading, such as <c>ACT ONE</c>, <c>ACT 2</c>, <c>ACT III</c> or a television <c>TEASER</c>.</summary>
	public static bool IsAct(string text) => ActStart().IsMatch(Words(text));

	/// <summary>The characters an entrance or exit names, by key; empty when it means everyone.</summary>
	public static IReadOnlyList<string> MovementKeys(string text)
	{
		var names = Movement(text)?.Groups["names"];
		return names is { Success: true } && !IsEveryone(names.Value) ? [.. SplitNames(names.Value).Select(CharacterKeys.Of)] : [];
	}

	private static ScreenplayBlockKind CenteredKind(string text)
	{
		var words = Words(text);
		return words switch
		{
			_ when ActStart().IsMatch(words) => ScreenplayBlockKind.Act,
			"INTERVAL" or "INTERMISSION" => ScreenplayBlockKind.Interval,
			"CURTAIN" or "THE END" => ScreenplayBlockKind.EndOf,
			_ when words.StartsWith("END OF ", StringComparison.Ordinal) => ScreenplayBlockKind.EndOf,
			_ => ScreenplayBlockKind.Direction
		};
	}

	// "Enter ANA.", "Exit ANA.", "Exeunt.", "ANA and SAM enter.", "ANA exits." or "They all exit.", with names in capitals.
	private static ScreenplayBlockKind MovementKind(string text)
	{
		var match = text.Contains('\n') ? null : Movement(text);
		if (match is null)
		{
			return ScreenplayBlockKind.Direction;
		}

		var names = match.Groups["names"];
		if (names.Success && !IsEveryone(names.Value) && SplitNames(names.Value).Any(static name => name.Any(char.IsLower)))
		{
			return ScreenplayBlockKind.Direction;
		}

		return match.Groups["enter"].Success ? ScreenplayBlockKind.Entrance : ScreenplayBlockKind.Exit;
	}

	private static Match? Movement(string text)
	{
		var value = text.Trim();
		var match = Classic().Match(value);
		if (!match.Success)
		{
			match = Modern().Match(value);
		}

		return match.Success ? match : null;
	}

	private static bool IsEveryone(string names) => _everyone.Contains(CharacterKeys.Of(names));

	private static string[] SplitNames(string names) => Names().Split(names.Trim());

	private static string Words(string text) => FountainSyntax.PlainText(text).Trim().ToUpperInvariant();

	[GeneratedRegex(@"^(?:ACT\s+(?:\d+|[IVXLCDM]+|[A-Z]+(?:[ -][A-Z]+)?)|TEASER|COLD OPEN|TAG)$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex ActStart();

	[GeneratedRegex(@"^(?:(?<enter>Enter)|Exit|Exeunt)(?:\s+(?<names>[^.]+?))?\.?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Classic();

	[GeneratedRegex(@"^(?<names>[^.]+?)\s+(?:(?<enter>enters?)|exits?)\.?$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Modern();

	[GeneratedRegex(@"\s*,\s*(?:and\s+)?|\s+and\s+|\s*&\s*", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Names();
}
