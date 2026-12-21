namespace PanoramicData.Screenplay;

/// <summary>An item of the structure menu, which the third Return opens.</summary>
public enum StructureKind
{
	/// <summary>Ends the scene: <c>&gt;END OF SCENE&lt;</c>. The next scene's heading is offered at once.</summary>
	EndOfScene,

	/// <summary>A scene heading, such as <c>.SCENE 2</c>.</summary>
	NextScene,

	/// <summary>An interval: <c>&gt;INTERVAL&lt;</c>.</summary>
	Interval,

	/// <summary>Ends the act, such as <c>&gt;END OF ACT ONE&lt;</c>. The next act is offered at once.</summary>
	EndOfAct,

	/// <summary>An act heading, such as <c>&gt;ACT TWO&lt;</c>.</summary>
	NextAct,

	/// <summary>A song: a <c>~</c> lyric line.</summary>
	Song,

	/// <summary>The curtain: <c>&gt;CURTAIN&lt;</c>.</summary>
	Curtain,

	/// <summary>The end of the play: <c>&gt;THE END&lt;</c>.</summary>
	TheEnd
}
