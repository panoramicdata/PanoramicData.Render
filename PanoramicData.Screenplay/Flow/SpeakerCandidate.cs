namespace PanoramicData.Screenplay;

/// <summary>A character who could speak or be named next.</summary>
/// <param name="Key">The character's key, as <see cref="CharacterKeys.Of"/> gives it.</param>
/// <param name="Name">The name as written in a cue, in capitals.</param>
/// <param name="ShortName">A short name that picks the character too, in capitals.</param>
/// <param name="LineCount">The lines the character speaks in the whole script, not counting parentheticals.</param>
public sealed record SpeakerCandidate(string Key, string Name, string? ShortName, int LineCount)
{
	/// <summary>Whether the name or short name starts with typed letters, ignoring case.</summary>
	/// <param name="prefix">The letters; every candidate matches none.</param>
	/// <returns>Whether the candidate matches.</returns>
	public bool Matches(string prefix)
	{
		ArgumentNullException.ThrowIfNull(prefix);
		return Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
			|| (ShortName?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ?? false);
	}
}
