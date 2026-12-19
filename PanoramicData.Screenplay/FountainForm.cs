namespace PanoramicData.Screenplay;

/// <summary>The Fountain syntax a block was written in.</summary>
public enum FountainForm
{
	/// <summary>An action paragraph, optionally forced with <c>!</c>.</summary>
	Action,

	/// <summary>A scene heading: <c>INT.</c>, <c>EXT.</c> and the like, or forced with a leading <c>.</c>.</summary>
	Heading,

	/// <summary>A section: one or more <c>#</c> marks and a title.</summary>
	Section,

	/// <summary>A character cue and the dialogue below it.</summary>
	Dialogue,

	/// <summary>Centred text, written as <c>&gt;text&lt;</c>.</summary>
	Centered,

	/// <summary>A transition: an upper-case line ending in <c>TO:</c>, a known transition, or forced with <c>&gt;</c>.</summary>
	Transition,

	/// <summary>One or more lyric lines, each starting with <c>~</c>.</summary>
	Lyric,

	/// <summary>A page break: three or more <c>=</c> marks.</summary>
	PageBreak,

	/// <summary>A synopsis: a line starting with one <c>=</c>.</summary>
	Synopsis,

	/// <summary>A note written as <c>[[note]]</c> on lines of its own.</summary>
	Note
}
