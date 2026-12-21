namespace PanoramicData.Screenplay;

public static partial class FlowGrammar
{
	// Writing: keys do what they always do, except Return, which opens a new block on an empty line, continues a lyric,
	// and opens a new block after a heading; and Tab, which completes a character's name in capitals.
	private static FlowResult Text(Step step) => step.Key.Kind switch
	{
		FlowKeyKind.Character => step.Typing(FlowMode.Text),
		FlowKeyKind.Enter => TextReturn(step.State),
		FlowKeyKind.Backspace => step.Erase(),
		FlowKeyKind.Tab => CompleteName(step),
		_ => step.Ignore()
	};

	private static FlowResult TextReturn(FlowState state)
	{
		var (start, end) = LineAt(state.Text, state.Caret);
		var line = state.Text[start..end];
		if (line.Length == 0)
		{
			return OpenBlock(state, state.Text.Insert(state.Caret, "\n"), state.Caret + 1, false);
		}

		var atEnd = state.Caret == end;
		if (line == "~" && atEnd)
		{
			return OpenBlock(state, string.Concat(state.Text.AsSpan(0, start), "\n", state.Text.AsSpan(end)), start + 1, true);
		}

		if (line.StartsWith('~'))
		{
			return Done(state, Insert(state, "\n~", FlowMode.Text), true);
		}

		return atEnd && FlowLines.IsStructural(line.Trim())
			? OpenBlock(state, state.Text.Insert(state.Caret, "\n\n"), state.Caret + 2, true)
			: Done(state, Insert(state, "\n", FlowMode.Text), false);
	}

	private static FlowResult OpenBlock(FlowState state, string text, int caret, bool handled)
	{
		var separated = Separate(text, caret);
		return Done(state, At(separated, caret, FlowMode.Block), handled || separated.Length != text.Length);
	}

	private static FlowResult CompleteName(Step step)
	{
		var match = NameAtCaret(step, out var start);
		return match is null
			? step.Ignore()
			: Done(step.State, Replace(step.State, start, match.Name, FlowMode.Text) with { Before = step.State }, true);
	}

	// The character whose name the word before the caret, two letters or more, starts.
	private static SpeakerCandidate? NameAtCaret(Step step, out int start)
	{
		var text = step.State.Text;
		var caret = step.State.Caret;
		start = caret;
		while (start > 0 && char.IsLetter(text[start - 1]))
		{
			start--;
		}

		if (caret - start < 2 || (caret < text.Length && char.IsLetter(text[caret])))
		{
			return null;
		}

		return SpeakerRanking.Rank(step.Reading.Speakers, text[start..caret], WhoOrder.RecentSpeaker).FirstOrDefault();
	}

	// A free stage direction, started with Tab alone: typing writes it, and Return, Escape or Backspace go back.
	private static FlowResult Direction(Step step) => step.Key.Kind switch
	{
		FlowKeyKind.Character => step.Typing(FlowMode.Text),
		FlowKeyKind.Enter or FlowKeyKind.Escape or FlowKeyKind.Backspace => step.Switch(FlowMode.Block),
		_ => step.Swallow()
	};
}
