namespace PanoramicData.Screenplay;

/// <summary>What a block of a script is, whichever Fountain syntax wrote it.</summary>
public enum ScreenplayBlockKind
{
	/// <summary>An act heading, such as <c>&gt;ACT ONE&lt;</c> or a <c>#</c> section.</summary>
	Act,

	/// <summary>A scene heading, such as <c>.SCENE 1</c>, <c>INT. KITCHEN - NIGHT</c> or a <c>##</c> section.</summary>
	Scene,

	/// <summary>A character's cue followed by their lines and parentheticals.</summary>
	Speech,

	/// <summary>A stage direction: action, a transition or other centred text.</summary>
	Direction,

	/// <summary>A direction that brings named characters on stage.</summary>
	Entrance,

	/// <summary>A direction that takes characters off stage.</summary>
	Exit,

	/// <summary>Lyrics, written as <c>~</c> lines.</summary>
	Song,

	/// <summary>An interval, written as <c>&gt;INTERVAL&lt;</c>.</summary>
	Interval,

	/// <summary>An ending, such as <c>&gt;END OF ACT ONE&lt;</c>, <c>&gt;CURTAIN&lt;</c> or <c>&gt;THE END&lt;</c>.</summary>
	EndOf,

	/// <summary>The writer's own note or synopsis, which is never printed.</summary>
	Note,

	/// <summary>A forced page break, written as <c>===</c>.</summary>
	PageBreak
}
