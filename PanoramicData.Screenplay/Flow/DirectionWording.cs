namespace PanoramicData.Screenplay;

/// <summary>
/// How one convention words a direction. <c>{who}</c> stands for the characters, such as <c>CINDERELLA and BUTTONS</c>,
/// and <c>{caret}</c> marks where the caret goes; without it, the caret goes after the direction.
/// </summary>
/// <param name="One">The wording for one character, or for a direction that takes none, such as <c>{who} exits.</c></param>
/// <param name="Several">The wording for several characters, such as <c>{who} exit.</c>; <paramref name="One"/> when absent.</param>
/// <param name="Everyone">The wording when everyone is meant, such as <c>They all exit.</c>; <paramref name="Several"/> when absent.</param>
public sealed record DirectionWording(string One, string? Several = null, string? Everyone = null)
{
	/// <summary>The marker for the characters.</summary>
	public static string WhoMarker => "{who}";

	/// <summary>The marker for where the caret goes.</summary>
	public static string CaretMarker => "{caret}";

	/// <summary>The wording for a number of characters.</summary>
	/// <param name="count">How many characters are named.</param>
	/// <param name="everyone">Whether everyone is meant.</param>
	/// <returns>The wording.</returns>
	public string For(int count, bool everyone)
	{
		if (everyone)
		{
			return Everyone ?? Several ?? One;
		}

		return count > 1 ? Several ?? One : One;
	}
}
