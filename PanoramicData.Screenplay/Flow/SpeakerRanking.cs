namespace PanoramicData.Screenplay;

/// <summary>
/// Ranks the characters who could speak next, or be named in a direction. Within a tier, characters are ordered by the
/// lines they speak in the whole script, most first, then by key.
/// </summary>
public static class SpeakerRanking
{
	/// <summary>
	/// Ranks the next speaker: the most recent speaker in the scene if on stage; the others on stage; the scene's cast
	/// off stage; everyone else. The previous speaker goes last, because two speeches in a row by one person are rare.
	/// </summary>
	/// <param name="context">The characters and the scene.</param>
	/// <param name="prefix">Letters the name or short name must start with; empty for everyone.</param>
	/// <returns>The matching characters, best first.</returns>
	public static IReadOnlyList<SpeakerCandidate> Rank(SpeakerContext context, string prefix) =>
		Order(context, prefix, SpeechTier);

	/// <summary>
	/// Ranks who a direction names. <see cref="WhoOrder.RecentSpeaker"/> puts the last speaker first if on stage, then the
	/// most recent other speaker, the others on stage, the scene's cast and everyone else. <see cref="WhoOrder.OffStage"/>
	/// puts the scene's cast who are off stage first, then everyone else off stage, then those on stage.
	/// </summary>
	/// <param name="context">The characters and the scene.</param>
	/// <param name="prefix">Letters the name or short name must start with; empty for everyone.</param>
	/// <param name="order">Who comes first.</param>
	/// <returns>The matching characters, best first.</returns>
	public static IReadOnlyList<SpeakerCandidate> Rank(SpeakerContext context, string prefix, WhoOrder order) =>
		Order(context, prefix, order == WhoOrder.OffStage ? EnteringTier : RecentTier);

	private static List<SpeakerCandidate> Order(SpeakerContext context, string prefix, Func<SpeakerContext, string, int> tier)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(prefix);
		return [.. context.Characters
			.Where(candidate => candidate.Matches(prefix))
			.OrderBy(candidate => tier(context, candidate.Key))
			.ThenByDescending(static candidate => candidate.LineCount)
			.ThenBy(static candidate => candidate.Key, StringComparer.Ordinal)];
	}

	private static int SpeechTier(SpeakerContext context, string key)
	{
		if (key == context.PreviousSpeaker)
		{
			return 4;
		}

		if (key == context.RecentSpeaker && context.OnStage.Contains(key))
		{
			return 0;
		}

		return StageTier(context, key) + 1;
	}

	private static int RecentTier(SpeakerContext context, string key)
	{
		var onStage = context.OnStage.Contains(key);
		if (onStage && key == context.PreviousSpeaker)
		{
			return 0;
		}

		if (onStage && key == context.RecentSpeaker)
		{
			return 1;
		}

		return StageTier(context, key) + 2;
	}

	// On stage, then the scene's cast, then everyone else.
	private static int StageTier(SpeakerContext context, string key)
	{
		if (context.OnStage.Contains(key))
		{
			return 0;
		}

		return context.SceneCast.Contains(key) ? 1 : 2;
	}

	private static int EnteringTier(SpeakerContext context, string key)
	{
		if (context.OnStage.Contains(key))
		{
			return 2;
		}

		return context.SceneCast.Contains(key) ? 0 : 1;
	}
}
