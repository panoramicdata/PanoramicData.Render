namespace PanoramicData.Screenplay;

/// <summary>What the flow grammar reads a paragraph of the text as.</summary>
internal enum FlowParagraphKind
{
	Other,
	Speech,
	Entrance,
	Exit,
	Act,
	Scene,
	Interval,
	SceneEnd,
	ActEnd,
	Curtain,
	End
}
