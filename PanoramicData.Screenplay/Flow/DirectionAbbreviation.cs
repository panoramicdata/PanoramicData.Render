namespace PanoramicData.Screenplay;

/// <summary>One entry of a script's abbreviation list: letters that Tab completes into a stage direction.</summary>
public sealed record DirectionAbbreviation
{
	/// <summary>The letters typed, such as <c>x</c> or <c>si</c>.</summary>
	public required string Abbreviation { get; init; }

	/// <summary>The direction's name, shown as a hint, such as <c>Exit</c>.</summary>
	public required string Name { get; init; }

	/// <summary>The wording in the Modern convention.</summary>
	public required DirectionWording Modern { get; init; }

	/// <summary>The wording in the Classic convention.</summary>
	public required DirectionWording Classic { get; init; }

	/// <summary>Whether the direction takes characters, and so asks who.</summary>
	public bool AsksWho { get; init; }

	/// <summary>Who is offered first when the direction asks who.</summary>
	public WhoOrder WhoFirst { get; init; }

	/// <summary>The wording in a convention.</summary>
	/// <param name="convention">The convention.</param>
	/// <returns>The wording.</returns>
	public DirectionWording WordingFor(DirectionConvention convention) =>
		convention == DirectionConvention.Classic ? Classic : Modern;
}
