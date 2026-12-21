namespace PanoramicData.Screenplay;

/// <summary>What speaker ranking reads: the characters, who is on stage, the scene's cast and who spoke last.</summary>
public sealed record SpeakerContext
{
	/// <summary>Every character, with their line counts.</summary>
	public IReadOnlyList<SpeakerCandidate> Characters { get; init; } = [];

	/// <summary>The keys of the characters on stage at the caret.</summary>
	public IReadOnlySet<string> OnStage { get; init; } = new HashSet<string>();

	/// <summary>The keys of the characters who speak or are named in the scene at the caret, before or after it.</summary>
	public IReadOnlySet<string> SceneCast { get; init; } = new HashSet<string>();

	/// <summary>The key of the last speaker in the scene before the caret, if anyone has spoken.</summary>
	public string? PreviousSpeaker { get; init; }

	/// <summary>The key of the most recent speaker in the scene before the caret other than <see cref="PreviousSpeaker"/>.</summary>
	public string? RecentSpeaker { get; init; }
}
