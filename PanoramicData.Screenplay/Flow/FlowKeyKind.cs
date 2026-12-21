namespace PanoramicData.Screenplay;

/// <summary>What kind of input a <see cref="FlowKey"/> is.</summary>
public enum FlowKeyKind
{
	/// <summary>Typed text: a letter, a space or any other character.</summary>
	Character,

	/// <summary>Return.</summary>
	Enter,

	/// <summary>Tab.</summary>
	Tab,

	/// <summary>Backspace.</summary>
	Backspace,

	/// <summary>Escape.</summary>
	Escape,

	/// <summary>Undo: Ctrl+Z or Cmd+Z.</summary>
	Undo,

	/// <summary>Pasted text, which is inserted as it is and never put through the grammar.</summary>
	Paste,

	/// <summary>An option chosen from the list of suggestions, by its index.</summary>
	Choose
}
