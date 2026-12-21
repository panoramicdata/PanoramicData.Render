namespace PanoramicData.Screenplay;

/// <summary>What the flow grammar knows besides the text: the cast, the abbreviation list and the convention.</summary>
public sealed record FlowContext
{
	/// <summary>Characters the host knows of. Characters who speak or are named in the text are added to them.</summary>
	public IReadOnlyList<FlowCastMember> Cast { get; init; } = [];

	/// <summary>The script's direction abbreviations.</summary>
	public AbbreviationList Abbreviations { get; init; } = AbbreviationList.Defaults;

	/// <summary>How the script words its directions.</summary>
	public DirectionConvention Convention { get; init; }
}
