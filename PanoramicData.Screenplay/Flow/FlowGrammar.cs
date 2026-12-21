namespace PanoramicData.Screenplay;

/// <summary>
/// The keystroke grammar of writing with flow: a pure state machine over keys, the Fountain text, the caret, the cast and
/// the abbreviation list, whose output is text changes. Return twice opens a new block; at a new block a letter then Space
/// picks the speaker, a letter or two then Tab completes a stage direction, Space alone picks the other speaker of a
/// two-hander, Tab alone starts a free direction, and a third Return opens the structure menu. Undo takes back the last
/// automatic choice first. The conformance fixtures in the package's <c>fixtures/flow</c> folder hold every rule, so that
/// another implementation, such as the JavaScript one in PanoramicData.Blazor, can run the same cases.
/// </summary>
public static partial class FlowGrammar
{
	private static readonly Dictionary<FlowMode, Func<Step, FlowResult>> _handlers = new()
	{
		[FlowMode.Text] = Text,
		[FlowMode.Block] = Block,
		[FlowMode.Typed] = Typed,
		[FlowMode.NewCharacter] = NewCharacter,
		[FlowMode.Speech] = Speech,
		[FlowMode.Direction] = Direction,
		[FlowMode.Who] = Who,
		[FlowMode.Structure] = Structure
	};

	/// <summary>The state at a caret, such as when the editor opens or the caret is moved: a new block on an empty line after a blank one, otherwise writing.</summary>
	/// <param name="text">The Fountain text, with line feeds.</param>
	/// <param name="caret">The caret's offset.</param>
	/// <returns>The state.</returns>
	public static FlowState Begin(string text, int caret)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentOutOfRangeException.ThrowIfNegative(caret);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(caret, text.Length);
		return At(text, caret, IsBlockPosition(text, caret) ? FlowMode.Block : FlowMode.Text);
	}

	/// <summary>Applies one key.</summary>
	/// <param name="state">The state before the key.</param>
	/// <param name="key">The key.</param>
	/// <param name="context">The cast, the abbreviation list and the convention.</param>
	/// <returns>The new state and the text changes.</returns>
	public static FlowResult Press(FlowState state, FlowKey key, FlowContext context)
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(context);
		return key.Kind switch
		{
			FlowKeyKind.Undo => state.Before is null ? new FlowResult(state, [], false) : Restore(state),
			FlowKeyKind.Paste => Done(state, Begin(state.Text.Insert(state.Caret, key.Text), state.Caret + key.Text.Length), false),
			_ => _handlers[state.Mode](new Step(state, key, context))
		};
	}

	/// <summary>Applies keys in order.</summary>
	/// <param name="state">The state before the keys.</param>
	/// <param name="keys">The keys.</param>
	/// <param name="context">The cast, the abbreviation list and the convention.</param>
	/// <returns>The state after the keys.</returns>
	public static FlowState Press(FlowState state, IEnumerable<FlowKey> keys, FlowContext context)
	{
		ArgumentNullException.ThrowIfNull(keys);
		return keys.Aggregate(state, (current, key) => Press(current, key, context).State);
	}

	/// <summary>Whether a caret is at a new block: on an empty line at the start, or after an empty line.</summary>
	/// <param name="text">The text.</param>
	/// <param name="caret">The caret's offset.</param>
	/// <returns>Whether it is.</returns>
	public static bool IsBlockPosition(string text, int caret)
	{
		ArgumentNullException.ThrowIfNull(text);
		var lineStart = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
		var empty = lineStart == caret && (caret == text.Length || text[caret] == '\n');
		return empty && (lineStart < 2 || text[lineStart - 2] == '\n');
	}

	internal static IReadOnlyList<TextChange> Changes(string before, string after)
	{
		if (before == after)
		{
			return [];
		}

		var shorter = Math.Min(before.Length, after.Length);
		var prefix = 0;
		while (prefix < shorter && before[prefix] == after[prefix])
		{
			prefix++;
		}

		var suffix = 0;
		while (suffix < shorter - prefix && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])
		{
			suffix++;
		}

		return [new TextChange(prefix, before.Length - prefix - suffix, after[prefix..(after.Length - suffix)])];
	}

	private static FlowResult Done(FlowState from, FlowState to, bool handled, string? added = null) =>
		new(to, Changes(from.Text, to.Text), handled) { AddedCharacter = added };

	private static FlowResult Restore(FlowState state) => Done(state, state.Before!, true);

	private static FlowState At(string text, int caret, FlowMode mode) => new() { Text = text, Caret = caret, Mode = mode };

	private static FlowState Same(FlowState state, FlowMode mode) => At(state.Text, state.Caret, mode);

	private static FlowState Insert(FlowState state, string text, FlowMode mode) =>
		At(state.Text.Insert(state.Caret, text), state.Caret + text.Length, mode);

	private static FlowState Replace(FlowState state, int start, string text, FlowMode mode) =>
		At(string.Concat(state.Text.AsSpan(0, start), text, state.Text.AsSpan(state.Caret)), start + text.Length, mode);

	private static FlowState Erased(FlowState state) => state.Caret == 0
		? Same(state, FlowMode.Text)
		: At(state.Text.Remove(state.Caret - 1, 1), state.Caret - 1, FlowMode.Text);

	// Keeps a blank line between a new block at the caret and any text after it.
	private static string Separate(string text, int caret)
	{
		var newlines = 0;
		while (newlines < 2 && caret + newlines < text.Length && text[caret + newlines] == '\n')
		{
			newlines++;
		}

		return newlines < 2 && caret + newlines < text.Length ? text.Insert(caret, new string('\n', 2 - newlines)) : text;
	}

	private static (int Start, int End) LineAt(string text, int caret)
	{
		var start = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
		var end = text.IndexOf('\n', caret);
		return (start, end < 0 ? text.Length : end);
	}

	private static string Title(string name) => string.Join(' ', name.Split(' ').Select(static word =>
		word.Length == 0 ? word : string.Concat(word[..1].ToUpperInvariant(), word[1..].ToLowerInvariant())));

	private static string Announce(string label, int index, int count) => $"{label}, {index + 1} of {count}";

	private static string Rest(string name, string prefix) =>
		name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? name[prefix.Length..] : string.Empty;

	/// <summary>One key being applied, with what it reads from the text worked out when first needed.</summary>
	private sealed class Step(FlowState state, FlowKey key, FlowContext context)
	{
		public FlowState State => state;

		public FlowKey Key => key;

		public FlowContext Context => context;

		public FlowReading Reading => field ??= FlowReading.Read(state.Text, state.Caret, context.Cast);

		public bool IsLetter => key.Kind == FlowKeyKind.Character && key.Text.Length > 0 && char.IsLetter(key.Text[0]);

		public int Index => int.TryParse(key.Text, System.Globalization.CultureInfo.InvariantCulture, out var index) ? index : -1;

		public bool Is(char character) => key.Kind == FlowKeyKind.Character && key.Text.Length == 1 && key.Text[0] == character;

		public FlowResult Typing(FlowMode mode) => Done(state, Insert(state, key.Text, mode), false);

		public FlowResult Erase()
		{
			var erased = Erased(state);
			return Done(state, erased with { Mode = IsBlockPosition(erased.Text, erased.Caret) ? FlowMode.Block : FlowMode.Text }, false);
		}

		public FlowResult Ignore() => new(state, [], false);

		public FlowResult Swallow() => new(state, [], true);

		public FlowResult Switch(FlowMode mode) => Done(state, Same(state, mode), true);
	}
}
