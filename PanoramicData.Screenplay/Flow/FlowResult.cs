namespace PanoramicData.Screenplay;

/// <summary>What one key did.</summary>
/// <param name="State">The state after the key.</param>
/// <param name="Changes">The text changes, in order, that turn the text before the key into the text after it.</param>
/// <param name="Handled">
/// Whether the grammar did something other than the key's usual effect. When <see langword="false"/>, the changes are
/// what an editor does anyway (inserting the character, a line feed, or deleting the character before the caret), so a
/// host may let its editor apply the key instead.
/// </param>
public sealed record FlowResult(FlowState State, IReadOnlyList<TextChange> Changes, bool Handled)
{
	/// <summary>The name of a character the key added, written as a cue for the first time, if it added one.</summary>
	public string? AddedCharacter { get; init; }
}
