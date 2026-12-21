using System.Globalization;

namespace PanoramicData.Screenplay;

/// <summary>One input to the flow grammar.</summary>
/// <param name="Kind">What kind of input it is.</param>
/// <param name="Text">The character typed, the text pasted, or the index chosen.</param>
public readonly record struct FlowKey(FlowKeyKind Kind, string Text = "")
{
	/// <summary>Return.</summary>
	public static FlowKey Enter => new(FlowKeyKind.Enter);

	/// <summary>Tab.</summary>
	public static FlowKey Tab => new(FlowKeyKind.Tab);

	/// <summary>Backspace.</summary>
	public static FlowKey Backspace => new(FlowKeyKind.Backspace);

	/// <summary>Escape.</summary>
	public static FlowKey Escape => new(FlowKeyKind.Escape);

	/// <summary>Undo.</summary>
	public static FlowKey Undo => new(FlowKeyKind.Undo);

	/// <summary>A typed character.</summary>
	/// <param name="character">The character.</param>
	/// <returns>The key.</returns>
	public static FlowKey Type(char character) => new(FlowKeyKind.Character, character.ToString());

	/// <summary>Pasted text.</summary>
	/// <param name="text">The text.</param>
	/// <returns>The key.</returns>
	public static FlowKey Paste(string text) => new(FlowKeyKind.Paste, text);

	/// <summary>An option chosen from the suggestions.</summary>
	/// <param name="index">The option's index.</param>
	/// <returns>The key.</returns>
	public static FlowKey Choose(int index) => new(FlowKeyKind.Choose, index.ToString(CultureInfo.InvariantCulture));

	/// <summary>
	/// Reads keys written as the conformance fixtures write them: each character is typed, except <c>{Enter}</c>,
	/// <c>{Tab}</c>, <c>{Backspace}</c>, <c>{Escape}</c>, <c>{Undo}</c>, <c>{Paste:text}</c> and <c>{Choose:n}</c>.
	/// </summary>
	/// <param name="keys">The keys, such as <c>{Enter}{Enter}c Hello.</c></param>
	/// <returns>The keys, in order.</returns>
	public static IReadOnlyList<FlowKey> Parse(string keys)
	{
		ArgumentNullException.ThrowIfNull(keys);
		var result = new List<FlowKey>();
		var index = 0;
		while (index < keys.Length)
		{
			var close = keys[index] == '{' ? keys.IndexOf('}', index) : -1;
			var named = close > index ? Named(keys[(index + 1)..close]) : null;
			result.Add(named ?? Type(keys[index]));
			index = named is null ? index + 1 : close + 1;
		}

		return result;
	}

	private static FlowKey? Named(string name)
	{
		var colon = name.IndexOf(':');
		var head = colon < 0 ? name : name[..colon];
		var argument = colon < 0 ? string.Empty : name[(colon + 1)..];
		return head switch
		{
			"Enter" => Enter,
			"Tab" => Tab,
			"Backspace" => Backspace,
			"Escape" => Escape,
			"Undo" => Undo,
			"Paste" => Paste(argument),
			"Choose" => new FlowKey(FlowKeyKind.Choose, argument),
			_ => null
		};
	}
}
