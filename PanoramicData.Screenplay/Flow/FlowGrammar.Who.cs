namespace PanoramicData.Screenplay;

public static partial class FlowGrammar
{
	// A direction asking who: letters pick, as for a speaker; ",", "&" or Space adds the pick; "*" means everyone; Return
	// or Tab writes the direction.
	private static FlowResult Who(Step step)
	{
		var entry = step.Context.Abbreviations.Get(step.State.Abbreviation ?? string.Empty);
		if (entry is null)
		{
			return step.Switch(FlowMode.Text);
		}

		return step.Key.Kind switch
		{
			FlowKeyKind.Character => WhoCharacter(step, entry),
			FlowKeyKind.Enter or FlowKeyKind.Tab => FinishWho(step, entry),
			FlowKeyKind.Backspace => WhoBack(step),
			FlowKeyKind.Escape => step.Switch(FlowMode.Text),
			_ => ChooseWho(step, entry)
		};
	}

	private static FlowResult WhoCharacter(Step step, DirectionAbbreviation entry)
	{
		if (step.IsLetter)
		{
			return CycleOrNarrow(step, WhoCandidates(step, entry).Count);
		}

		if (step.Is(',') || step.Is('&') || step.Is(' '))
		{
			return AddWho(step, entry, step.State.Cycle);
		}

		return step.Is('*') ? WriteDirection(step.State, step.Context, entry, [], true) : step.Swallow();
	}

	private static List<SpeakerCandidate> WhoCandidates(Step step, DirectionAbbreviation entry) =>
		[.. SpeakerRanking.Rank(step.Reading.Speakers, step.State.Prefix, entry.WhoFirst).Where(candidate => !step.State.Chosen.Contains(candidate.Name))];

	private static string? CurrentWho(Step step, DirectionAbbreviation entry, int index)
	{
		var candidates = WhoCandidates(step, entry);
		if (candidates.Count > 0)
		{
			return candidates[index % candidates.Count].Name;
		}

		return step.State.Prefix.Length > 0 ? CharacterKeys.Of(step.State.Prefix) : null;
	}

	private static FlowResult AddWho(Step step, DirectionAbbreviation entry, int index)
	{
		var pick = CurrentWho(step, entry, index);
		return pick is null ? step.Swallow() : ShowChosen(step.State, [.. step.State.Chosen, pick]);
	}

	// Shows the characters chosen so far where the direction will go.
	private static FlowResult ShowChosen(FlowState state, IReadOnlyList<string> chosen)
	{
		var text = chosen.Count == 0 ? string.Empty : string.Join(", ", chosen) + ", ";
		return Done(state, state with { Text = Replace(state, state.Start, text, FlowMode.Who).Text, Caret = state.Start + text.Length, Chosen = chosen, Prefix = string.Empty, Cycle = 0 }, true);
	}

	private static FlowResult FinishWho(Step step, DirectionAbbreviation entry)
	{
		var state = step.State;
		var pick = state.Prefix.Length > 0 || state.Chosen.Count == 0 ? CurrentWho(step, entry, state.Cycle) : null;
		IReadOnlyList<string> names = pick is null ? state.Chosen : [.. state.Chosen, pick];
		return WriteDirection(state, step.Context, entry, names, names.Count == 0);
	}

	private static FlowResult WhoBack(Step step)
	{
		var state = step.State;
		if (state.Prefix.Length > 0)
		{
			var erased = Erased(state);
			return Done(state, state with { Text = erased.Text, Caret = erased.Caret, Prefix = state.Prefix[..^1], Cycle = 0 }, false);
		}

		if (state.Chosen.Count > 0)
		{
			return ShowChosen(state, [.. state.Chosen.Take(state.Chosen.Count - 1)]);
		}

		return state.Before is null ? step.Switch(FlowMode.Block) : Restore(state);
	}

	private static FlowResult ChooseWho(Step step, DirectionAbbreviation entry)
	{
		var count = WhoCandidates(step, entry).Count;
		if (step.Index == count)
		{
			return WriteDirection(step.State, step.Context, entry, [], true);
		}

		return step.Index >= 0 && step.Index < count ? AddWho(step, entry, step.Index) : step.Swallow();
	}

	private static FlowResult WriteDirection(FlowState state, FlowContext context, DirectionAbbreviation entry, IReadOnlyList<string> names, bool everyone)
	{
		var (text, caret) = Wording(entry, context.Convention, names, everyone);
		var written = Replace(state, state.Start, text, FlowMode.Text);
		return Done(state, written with { Caret = state.Start + caret, Before = state }, true);
	}

	// A direction in a convention, with the caret's offset in it.
	private static (string Text, int Caret) Wording(DirectionAbbreviation entry, DirectionConvention convention, IReadOnlyList<string> names, bool everyone)
	{
		var text = entry.WordingFor(convention).For(names.Count, everyone).Replace(DirectionWording.WhoMarker, JoinNames(names), StringComparison.Ordinal);
		var caret = text.IndexOf(DirectionWording.CaretMarker, StringComparison.Ordinal);
		text = text.Replace(DirectionWording.CaretMarker, string.Empty, StringComparison.Ordinal);
		return (text, caret < 0 ? text.Length : caret);
	}

	private static string JoinNames(IReadOnlyList<string> names) => names.Count < 2
		? string.Concat(names)
		: $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
}
