namespace PanoramicData.Screenplay;

/// <summary>One element of a script, such as a scene heading, a speech or a stage direction.</summary>
public sealed record ScreenplayBlock
{
	/// <summary>The block's stable identity.</summary>
	public BlockId Id { get; internal init; }

	/// <summary>What the block is.</summary>
	public ScreenplayBlockKind Kind { get; internal init; }

	/// <summary>The Fountain syntax the block was written in.</summary>
	public FountainForm Form { get; internal init; }

	/// <summary>Where the block lies in the source, from the start of its first line to the end of its last.</summary>
	public TextRange Range { get; internal init; }

	/// <summary>
	/// The block's text without its Fountain marks: a heading without its <c>.</c> or scene number, centred text without
	/// its brackets, the lines of an action paragraph or song joined with line feeds, or a speech's cue.
	/// </summary>
	public string Text { get; internal init; } = string.Empty;

	/// <summary>A speech's cue as written, without <c>@</c> or the dual-dialogue <c>^</c>, such as <c>ANA (V.O.)</c>.</summary>
	public string? Cue { get; internal init; }

	/// <summary>The speaker's name as written in the cue, without an extension.</summary>
	public string? Character { get; internal init; }

	/// <summary>The key of the speaker, which identifies the character however the cue is written.</summary>
	public string? CharacterKey { get; internal init; }

	/// <summary>The cue's extension with its brackets, such as <c>(V.O.)</c>, if it has one.</summary>
	public string? Extension { get; internal init; }

	/// <summary>Whether the speech is the second half of dual dialogue, marked with <c>^</c>.</summary>
	public bool IsDualDialogue { get; internal init; }

	/// <summary>A speech's lines and parentheticals, in order.</summary>
	public IReadOnlyList<SpeechLine> Lines { get; internal init; } = [];

	/// <summary>The keys of the characters an entrance or exit names; empty when it means everyone, such as <c>Exeunt.</c></summary>
	public IReadOnlyList<string> CharacterKeys { get; internal init; } = [];

	/// <summary>The number of <c>#</c> marks of a section, or zero.</summary>
	public int SectionDepth { get; internal init; }
}
