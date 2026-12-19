namespace PanoramicData.Screenplay;

/// <summary>Whether two blocks say the same thing.</summary>
internal static class BlockContent
{
	public static bool Same(ScreenplayBlock before, ScreenplayBlock after, IReadOnlyDictionary<string, string> renamed)
	{
		if (before.Kind != after.Kind)
		{
			return false;
		}

		return before.Kind switch
		{
			ScreenplayBlockKind.Speech => SameSpeech(before, after, renamed),
			ScreenplayBlockKind.Entrance or ScreenplayBlockKind.Exit =>
				before.CharacterKeys.Select(key => Rename(key, renamed)).SequenceEqual(after.CharacterKeys, StringComparer.Ordinal),
			_ => string.Equals(before.Text, after.Text, StringComparison.Ordinal)
		};
	}

	private static bool SameSpeech(ScreenplayBlock before, ScreenplayBlock after, IReadOnlyDictionary<string, string> renamed) =>
		string.Equals(Rename(before.CharacterKey!, renamed), after.CharacterKey, StringComparison.Ordinal)
		&& string.Equals(before.Extension, after.Extension, StringComparison.Ordinal)
		&& before.IsDualDialogue == after.IsDualDialogue
		&& before.Lines.SequenceEqual(after.Lines);

	private static string Rename(string key, IReadOnlyDictionary<string, string> renamed) => renamed.GetValueOrDefault(key, key);
}
