using System.Globalization;

namespace PanoramicData.Screenplay.Test;

/// <summary>Scripts and helpers shared by the tests.</summary>
internal static class Scripts
{
	public static readonly string Stage = """
		Title: A Small Light
		Author: Jules Poster

		>CHARACTERS<

		ANA - the caretaker

		>ACT I<

		.SCENE 1

		A light glows in the window.

		Enter ANA and SAM.

		@ANA
		(quietly)
		I found the key.

		SAM
		Then who locked the door?

		ANA exits.

		>INTERVAL<

		.SCENE 2

		A door closes.

		>END OF ACT I<
		""".ReplaceLineEndings("\n");

	// The outline-style script of the stage reader: sections for acts and scenes, synopses as beats, page breaks.
	public static readonly string Outline = """
		Title: The Test
		Credit: Written by
		Author: Someone

		# Act One

		## The kitchen

		INT. KITCHEN - NIGHT

		A small kitchen. [[A note to leave out.]] MOTHER stirs a pot.

		MOTHER (V.O.)
		(quietly)
		Is that you?
		(louder)
		Is that you, Jack?

		JACK ^
		It is.

		/* An old line
		in the boneyard */
		CUT TO:

		===

		= Jack and Mother argue about the cow.

		@McCLANE
		Yippee.

		# Act Two

		.THE GARDEN

		> THE END <
		""".ReplaceLineEndings("\n");

	/// <summary>Reads a script, through the overload without a cancellation token.</summary>
	public static ScreenplayDocument Parse(string source) => ScreenplayDocument.Parse(source);

	/// <summary>A fixture's source, found by its path relative to the fixtures folder among the fixtures there.</summary>
	public static string Fixture(string relativePath)
	{
		var root = Path.Combine(AppContext.BaseDirectory, "Fixtures");
		var path = Directory.GetFiles(root, "*.fountain", SearchOption.AllDirectories)
			.Single(file => string.Equals(Path.GetRelativePath(root, file), relativePath, StringComparison.Ordinal));
		return File.ReadAllText(path).ReplaceLineEndings("\n");
	}

	public static IEnumerable<string> FixtureSources()
	{
		yield return Stage;
		yield return Outline;
		foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures"), "*.fountain", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
		{
			yield return File.ReadAllText(path).ReplaceLineEndings("\n");
		}
	}

	/// <summary>Everything about a block but its id, for comparing two readings.</summary>
	public static string Shape(ScreenplayBlock block) => string.Join('|',
		block.Kind,
		block.Form,
		block.Range.Start.ToString(CultureInfo.InvariantCulture),
		block.Range.Length.ToString(CultureInfo.InvariantCulture),
		block.Text,
		block.Cue,
		block.Character,
		block.CharacterKey,
		block.Extension,
		block.IsDualDialogue,
		string.Join('/', block.Lines.Select(static line => (line.IsParenthetical ? "p:" : "d:") + line.Text)),
		string.Join('/', block.CharacterKeys),
		block.SectionDepth.ToString(CultureInfo.InvariantCulture));

	/// <summary>What a block says, without where it is or its id.</summary>
	public static string Content(ScreenplayBlock block) => string.Join('|',
		block.Kind,
		block.Text,
		block.CharacterKey,
		block.Extension,
		block.IsDualDialogue,
		string.Join('/', block.Lines.Select(static line => (line.IsParenthetical ? "p:" : "d:") + line.Text)),
		string.Join('/', block.CharacterKeys));

	public static IEnumerable<string> Shapes(ScreenplayDocument document) => document.Blocks.Select(Shape);
}
