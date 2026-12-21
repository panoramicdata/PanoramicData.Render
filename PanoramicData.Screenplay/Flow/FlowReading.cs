namespace PanoramicData.Screenplay;

/// <summary>What the flow grammar reads from the text at the caret: the speakers and where the caret is in the structure.</summary>
internal sealed class FlowReading
{
	internal FlowReading(SpeakerContext speakers, StructurePosition position)
	{
		Speakers = speakers;
		Position = position;
	}

	public SpeakerContext Speakers { get; }

	public StructurePosition Position { get; }

	public static FlowReading Read(string text, int caret, IReadOnlyList<FlowCastMember> cast)
	{
		var paragraphs = FlowLines.Paragraphs(text);
		var before = paragraphs.Where(paragraph => paragraph.Start < caret).ToList();
		var sceneStart = before.FindLastIndex(static paragraph => paragraph.IsHeading);
		var sceneEnd = paragraphs.FindIndex(before.Count, static paragraph => paragraph.IsHeading);
		var scene = paragraphs.Take(sceneEnd < 0 ? paragraphs.Count : sceneEnd).Skip(sceneStart + 1).ToList();
		var sceneBefore = before.Skip(sceneStart + 1).ToList();
		var speeches = sceneBefore.Where(static paragraph => paragraph.Kind == FlowParagraphKind.Speech).Select(static paragraph => CharacterKeys.Of(paragraph.Name!)).ToList();
		var previous = speeches.LastOrDefault();
		var speakers = new SpeakerContext
		{
			Characters = Characters(paragraphs, cast),
			OnStage = OnStage(sceneBefore),
			SceneCast = scene.SelectMany(Named).Select(CharacterKeys.Of).ToHashSet(),
			PreviousSpeaker = previous,
			RecentSpeaker = speeches.LastOrDefault(key => key != previous)
		};
		return new FlowReading(speakers, StructurePosition.Read(before));
	}

	private static IEnumerable<string> Named(FlowParagraph paragraph) =>
		paragraph.Name is null ? paragraph.Names : [paragraph.Name];

	private static List<SpeakerCandidate> Characters(List<FlowParagraph> paragraphs, IReadOnlyList<FlowCastMember> cast)
	{
		var counts = new Dictionary<string, int>(StringComparer.Ordinal);
		var names = new Dictionary<string, (string Name, string? ShortName)>(StringComparer.Ordinal);
		foreach (var member in cast)
		{
			names.TryAdd(CharacterKeys.Of(member.Name), (member.Name.Trim().ToUpperInvariant(), member.ShortName?.Trim().ToUpperInvariant()));
		}

		foreach (var paragraph in paragraphs)
		{
			foreach (var name in Named(paragraph))
			{
				names.TryAdd(CharacterKeys.Of(name), (name.ToUpperInvariant(), null));
			}

			if (paragraph.Kind == FlowParagraphKind.Speech)
			{
				var key = CharacterKeys.Of(paragraph.Name!);
				counts[key] = counts.GetValueOrDefault(key) + paragraph.LineCount;
			}
		}

		return [.. names.Select(pair => new SpeakerCandidate(pair.Key, pair.Value.Name, pair.Value.ShortName, counts.GetValueOrDefault(pair.Key)))];
	}

	// Speaking, or an entrance, brings a character on; an exit takes them off, and an exit of everyone clears the stage.
	private static HashSet<string> OnStage(List<FlowParagraph> sceneBefore)
	{
		var onStage = new HashSet<string>(StringComparer.Ordinal);
		foreach (var paragraph in sceneBefore)
		{
			var keys = Named(paragraph).Select(CharacterKeys.Of);
			if (paragraph.Kind == FlowParagraphKind.Exit)
			{
				Leave(onStage, paragraph, keys);
			}
			else
			{
				onStage.UnionWith(keys);
			}
		}

		return onStage;
	}

	private static void Leave(HashSet<string> onStage, FlowParagraph paragraph, IEnumerable<string> keys)
	{
		if (paragraph.Names.Count == 0)
		{
			onStage.Clear();
		}
		else
		{
			onStage.ExceptWith(keys);
		}
	}
}
