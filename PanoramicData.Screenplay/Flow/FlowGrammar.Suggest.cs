namespace PanoramicData.Screenplay;

public static partial class FlowGrammar
{
	/// <summary>The prompt shown at a new block.</summary>
	public static string BlockPrompt => "Letter, then Space: speaker. Letter, then Tab: direction. Return: end of scene, act or interval.";

	private static readonly Dictionary<FlowMode, Func<Step, FlowSuggestion>> _suggesters = new()
	{
		[FlowMode.Text] = SuggestText,
		[FlowMode.Block] = static _ => new FlowSuggestion { Prompt = BlockPrompt },
		[FlowMode.Typed] = SuggestTyped,
		[FlowMode.NewCharacter] = static step => NewCharacterSuggestion(step.State.Prefix, string.Empty),
		[FlowMode.Speech] = static _ => new FlowSuggestion { Prompt = "Backspace: choose again." },
		[FlowMode.Direction] = static _ => new FlowSuggestion { Prompt = "Stage direction." },
		[FlowMode.Who] = SuggestWho,
		[FlowMode.Structure] = SuggestStructure
	};

	/// <summary>What an editor shows for a state: the listbox's options, the ghost text, a prompt and an announcement.</summary>
	/// <param name="state">The state.</param>
	/// <param name="context">The cast, the abbreviation list and the convention.</param>
	/// <returns>The suggestion.</returns>
	public static FlowSuggestion Suggest(FlowState state, FlowContext context)
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(context);
		return _suggesters[state.Mode](new Step(state, default, context));
	}

	private static FlowSuggestion SuggestText(Step step)
	{
		var match = NameAtCaret(step, out var start);
		return match is null
			? new FlowSuggestion()
			: new FlowSuggestion { Ghost = Rest(match.Name, step.State.Text[start..step.State.Caret]), Prompt = $"Tab: {match.Name}." };
	}

	private static FlowSuggestion SuggestTyped(Step step)
	{
		var state = step.State;
		var entry = step.Context.Abbreviations.Find(state.Prefix);
		var tab = entry is null ? string.Empty : $" Tab: {entry.Name}.";
		var candidates = Speakers(step);
		if (candidates.Count == 0)
		{
			return NewCharacterSuggestion(state.Prefix, tab);
		}

		var index = state.Cycle % candidates.Count;
		var name = candidates[index].Name;
		return new FlowSuggestion
		{
			Options = [.. candidates.Select(static candidate => candidate.Name)],
			Selected = index,
			Ghost = Rest(name, state.Prefix),
			Prompt = $"Space: {name}.{tab}",
			Announcement = Announce(Title(name), index, candidates.Count)
		};
	}

	private static FlowSuggestion NewCharacterSuggestion(string prefix, string tab)
	{
		var option = $"New character: {CharacterKeys.Of(prefix)}";
		return new FlowSuggestion { Options = [option], Selected = 0, Prompt = $"Return: new character.{tab}", Announcement = option };
	}

	private static FlowSuggestion SuggestWho(Step step)
	{
		var state = step.State;
		var entry = step.Context.Abbreviations.Get(state.Abbreviation ?? string.Empty);
		if (entry is null)
		{
			return new FlowSuggestion();
		}

		var candidates = WhoCandidates(step, entry);
		var index = candidates.Count == 0 ? -1 : state.Cycle % candidates.Count;
		var pick = CurrentWho(step, entry, state.Cycle);
		IReadOnlyList<string> names = pick is null ? state.Chosen : [.. state.Chosen, pick];
		return new FlowSuggestion
		{
			Options = [.. candidates.Select(static candidate => candidate.Name), "Everyone"],
			Selected = index,
			Ghost = index < 0 ? string.Empty : Rest(candidates[index].Name, state.Prefix),
			Prompt = Wording(entry, step.Context.Convention, names, names.Count == 0).Text,
			Announcement = index < 0 ? string.Empty : Announce(Title(candidates[index].Name), index, candidates.Count)
		};
	}

	private static FlowSuggestion SuggestStructure(Step step)
	{
		var items = StructureMenu.Items(step.Reading.Position);
		if (items.Count == 0)
		{
			return new FlowSuggestion();
		}

		var index = step.State.MenuIndex % items.Count;
		return new FlowSuggestion
		{
			Options = [.. items.Select(static item => item.Label)],
			Selected = index,
			Prompt = "Return: next. Space or the item's letter: write it. Escape: close.",
			Announcement = Announce(items[index].Label, index, items.Count)
		};
	}
}
