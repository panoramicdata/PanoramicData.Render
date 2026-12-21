namespace PanoramicData.Screenplay;

/// <summary>Who a direction that takes characters offers first.</summary>
public enum WhoOrder
{
	/// <summary>The most recent speaker first, then the others on stage, as for an exit.</summary>
	RecentSpeaker,

	/// <summary>Those off stage first, the scene's cast before the rest, as for an entrance.</summary>
	OffStage
}
