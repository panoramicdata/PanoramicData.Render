namespace PanoramicData.Screenplay;

/// <summary>
/// The items of the structure menu that fit where the caret is, in the order End of scene, Interval, End of act, Song,
/// Curtain and The end. A scene heading takes End of scene's place where no scene is open, and an act heading takes End
/// of act's place where no act is open.
/// </summary>
public static class StructureMenu
{
	private static readonly string[] _numbers =
	[
		"ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN",
		"ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN", "SEVENTEEN", "EIGHTEEN", "NINETEEN", "TWENTY"
	];

	/// <summary>The items that fit at a caret.</summary>
	/// <param name="text">The Fountain text.</param>
	/// <param name="caret">The caret's offset.</param>
	/// <returns>The items, in menu order; empty when nothing fits, such as after <c>&gt;THE END&lt;</c>.</returns>
	public static IReadOnlyList<StructureItem> Items(string text, int caret)
	{
		ArgumentNullException.ThrowIfNull(text);
		return Items(StructurePosition.Read(FlowLines.Paragraphs(text).Where(paragraph => paragraph.Start < caret)));
	}

	internal static IReadOnlyList<StructureItem> Items(StructurePosition position) => position.Last switch
	{
		FlowParagraphKind.Other => [NextScene(position), NextAct(position)],
		FlowParagraphKind.Act => [NextScene(position)],
		FlowParagraphKind.Scene => InScene(position),
		FlowParagraphKind.SceneEnd => Present(NextScene(position), Interval, ActEnding(position), Curtain, TheEnd),
		FlowParagraphKind.ActEnd => [Interval, NextAct(position), Curtain, TheEnd],
		FlowParagraphKind.Interval => [position.ActEnded ? NextAct(position) : NextScene(position)],
		FlowParagraphKind.Curtain => Present(Interval, position.Acts > 0 ? NextAct(position) : null, TheEnd),
		_ => []
	};

	private static StructureItem Interval => new(StructureKind.Interval, "i", "Interval", ">INTERVAL<", true);

	private static StructureItem Song => new(StructureKind.Song, "o", "Song", "~", false);

	private static StructureItem Curtain => new(StructureKind.Curtain, "c", "Curtain", ">CURTAIN<", true);

	private static StructureItem TheEnd => new(StructureKind.TheEnd, "t", "The end", ">THE END<", false);

	private static IReadOnlyList<StructureItem> InScene(StructurePosition position) => position.SceneHasContent
		? Present(new StructureItem(StructureKind.EndOfScene, "s", "End of scene", ">END OF SCENE<", true), ActEnding(position), Song, Curtain, TheEnd)
		: [Song];

	private static StructureItem? ActEnding(StructurePosition position) => position.Acts > 0
		? new StructureItem(StructureKind.EndOfAct, "a", "End of act", $">END OF ACT {Number(position.Acts)}<", true)
		: null;

	private static StructureItem NextScene(StructurePosition position)
	{
		var number = position.Scenes + 1;
		return new StructureItem(StructureKind.NextScene, "s", $"Scene {number}", $".SCENE {number}", false);
	}

	private static StructureItem NextAct(StructurePosition position)
	{
		var number = Number(position.Acts + 1);
		return new StructureItem(StructureKind.NextAct, "a", $"Act {number.ToLowerInvariant()}", $">ACT {number}<", true);
	}

	private static StructureItem[] Present(params StructureItem?[] items) => [.. items.OfType<StructureItem>()];

	private static string Number(int value) =>
		value <= _numbers.Length ? _numbers[value - 1] : value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
