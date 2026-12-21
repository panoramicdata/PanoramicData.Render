namespace PanoramicData.Screenplay;

public static partial class FlowGrammar
{
	// A new block: what is typed first decides it.
	private static FlowResult Block(Step step) => step.Key.Kind switch
	{
		FlowKeyKind.Character => BlockCharacter(step),
		FlowKeyKind.Tab => step.Switch(FlowMode.Direction),
		FlowKeyKind.Enter => OpenMenu(step),
		FlowKeyKind.Backspace => step.Erase(),
		FlowKeyKind.Choose => step.Swallow(),
		_ => step.Ignore()
	};

	private static FlowResult BlockCharacter(Step step)
	{
		var state = step.State;
		if (step.IsLetter)
		{
			return Done(state, Insert(state, step.Key.Text, FlowMode.Typed) with { Start = state.Caret, Prefix = step.Key.Text }, false);
		}

		if (step.Is(' '))
		{
			var top = SpeakerRanking.Rank(step.Reading.Speakers, string.Empty).FirstOrDefault();
			return top is null ? step.Swallow() : WriteCue(state, state.Caret, top.Name);
		}

		return step.Typing(FlowMode.Text);
	}

	private static FlowResult OpenMenu(Step step) =>
		StructureMenu.Items(step.Reading.Position).Count == 0 ? step.Swallow() : step.Switch(FlowMode.Structure);

	// A letter or two typed at a new block.
	private static FlowResult Typed(Step step) => step.Key.Kind switch
	{
		FlowKeyKind.Character => TypedCharacter(step),
		FlowKeyKind.Enter => AcceptOrAdd(step, step.State.Cycle),
		FlowKeyKind.Tab => CompleteDirection(step),
		FlowKeyKind.Backspace => ShortenPick(step, FlowMode.Typed),
		FlowKeyKind.Escape => step.Switch(FlowMode.Text),
		FlowKeyKind.Choose => ChooseSpeaker(step),
		_ => step.Ignore()
	};

	private static FlowResult TypedCharacter(Step step)
	{
		var state = step.State;
		if (step.IsLetter)
		{
			return CycleOrNarrow(step, Speakers(step).Count);
		}

		if (!step.Is(' '))
		{
			return step.Typing(FlowMode.Text);
		}

		return Speakers(step).Count > 0
			? AcceptOrAdd(step, state.Cycle)
			: Done(state, Insert(state, " ", FlowMode.NewCharacter) with { Start = state.Start, Prefix = state.Prefix + " " }, false);
	}

	private static IReadOnlyList<SpeakerCandidate> Speakers(Step step) => SpeakerRanking.Rank(step.Reading.Speakers, step.State.Prefix);

	// The same single letter again cycles the pick; any other letter narrows it.
	private static FlowResult CycleOrNarrow(Step step, int candidates)
	{
		var state = step.State;
		if (state.Prefix.Length == 1 && candidates > 0 && string.Equals(state.Prefix, step.Key.Text, StringComparison.OrdinalIgnoreCase))
		{
			return Done(state, state with { Cycle = state.Cycle + 1 }, true);
		}

		var inserted = Insert(state, step.Key.Text, state.Mode);
		return Done(state, state with { Text = inserted.Text, Caret = inserted.Caret, Prefix = state.Prefix + step.Key.Text, Cycle = 0 }, false);
	}

	private static FlowResult AcceptOrAdd(Step step, int index)
	{
		var state = step.State;
		var candidates = Speakers(step);
		if (candidates.Count > 0)
		{
			return WriteCue(state, state.Start, candidates[index % candidates.Count].Name);
		}

		var name = CharacterKeys.Of(state.Prefix);
		return WriteCue(state, state.Start, name, name);
	}

	private static FlowResult ChooseSpeaker(Step step)
	{
		var count = Math.Max(Speakers(step).Count, 1);
		return step.Index >= 0 && step.Index < count ? AcceptOrAdd(step, step.Index) : step.Swallow();
	}

	private static FlowResult WriteCue(FlowState before, int start, string name, string? added = null) =>
		Done(before, Replace(before, start, name + "\n", FlowMode.Speech) with { Start = start, Before = before }, true, added);

	private static FlowResult ShortenPick(Step step, FlowMode mode)
	{
		var state = step.State;
		var prefix = state.Prefix[..^1];
		var erased = Erased(state);
		return Done(state, erased with { Mode = prefix.Length == 0 ? FlowMode.Block : mode, Start = state.Start, Prefix = prefix }, false);
	}

	private static FlowResult CompleteDirection(Step step)
	{
		var state = step.State;
		var entry = step.Context.Abbreviations.Find(state.Prefix);
		if (entry is null)
		{
			return step.Switch(FlowMode.Text);
		}

		return entry.AsksWho
			? Done(state, Replace(state, state.Start, string.Empty, FlowMode.Who) with { Start = state.Start, Abbreviation = entry.Abbreviation, Before = state }, true)
			: WriteDirection(state, step.Context, entry, [], false);
	}

	// A new character's name, after a pick that matched no one.
	private static FlowResult NewCharacter(Step step)
	{
		var state = step.State;
		return step.Key.Kind switch
		{
			FlowKeyKind.Character => Done(state, Insert(state, step.Key.Text, FlowMode.NewCharacter) with { Start = state.Start, Prefix = state.Prefix + step.Key.Text }, false),
			FlowKeyKind.Enter or FlowKeyKind.Choose => AddCharacter(step),
			FlowKeyKind.Backspace => ShortenPick(step, FlowMode.NewCharacter),
			FlowKeyKind.Tab or FlowKeyKind.Escape => step.Switch(FlowMode.Text),
			_ => step.Ignore()
		};
	}

	private static FlowResult AddCharacter(Step step)
	{
		var state = step.State;
		var name = CharacterKeys.Of(state.Prefix);
		return name.Length == 0
			? Done(state, Replace(state, state.Start, string.Empty, FlowMode.Block), true)
			: WriteCue(state, state.Start, name, name);
	}

	// A speaker accepted, and their speech still empty.
	private static FlowResult Speech(Step step) => step.Key.Kind switch
	{
		FlowKeyKind.Character => step.Typing(FlowMode.Text),
		FlowKeyKind.Backspace => step.State.Before is null ? step.Erase() : Restore(step.State),
		FlowKeyKind.Escape => step.Switch(FlowMode.Text),
		_ => step.Swallow()
	};
}
