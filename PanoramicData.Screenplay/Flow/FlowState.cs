namespace PanoramicData.Screenplay;

/// <summary>The flow grammar's state: the text, the caret and what the grammar is in the middle of. A state never changes.</summary>
public sealed record FlowState
{
	/// <summary>The Fountain text, with line feeds.</summary>
	public string Text { get; init; } = string.Empty;

	/// <summary>The caret's offset in <see cref="Text"/>.</summary>
	public int Caret { get; init; }

	/// <summary>What the next key means.</summary>
	public FlowMode Mode { get; init; }

	/// <summary>Where the pick, the new name, the cue or the direction being written starts.</summary>
	public int Start { get; init; }

	/// <summary>The letters typed for the pick: a speaker, a new name or one of the characters a direction names.</summary>
	public string Prefix { get; init; } = string.Empty;

	/// <summary>How many times the same letter has cycled the pick.</summary>
	public int Cycle { get; init; }

	/// <summary>The abbreviation of the direction that is asking who.</summary>
	public string? Abbreviation { get; init; }

	/// <summary>The characters a direction has named so far, in capitals.</summary>
	public IReadOnlyList<string> Chosen { get; init; } = [];

	/// <summary>The highlighted item of the structure menu.</summary>
	public int MenuIndex { get; init; }

	/// <summary>The state before the last automatic choice, which Undo restores; <see langword="null"/> when the last key made none.</summary>
	public FlowState? Before { get; init; }
}
