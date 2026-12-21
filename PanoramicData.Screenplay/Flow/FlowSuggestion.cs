namespace PanoramicData.Screenplay;

/// <summary>What an editor shows for a state: the options of the listbox, the ghost text and a prompt.</summary>
public sealed record FlowSuggestion
{
	/// <summary>The options of the listbox, such as speakers, characters or structure items.</summary>
	public IReadOnlyList<string> Options { get; init; } = [];

	/// <summary>The index of the highlighted option, or -1.</summary>
	public int Selected { get; init; } = -1;

	/// <summary>Text shown faintly after the caret: what Space, Tab or Return would complete.</summary>
	public string Ghost { get; init; } = string.Empty;

	/// <summary>A short prompt saying what the keys do next.</summary>
	public string Prompt { get; init; } = string.Empty;

	/// <summary>What a screen reader announces, politely, such as <c>Charming, 2 of 3</c>.</summary>
	public string Announcement { get; init; } = string.Empty;
}
