namespace PanoramicData.Screenplay;

/// <summary>How a script words its stage directions, chosen per script.</summary>
public enum DirectionConvention
{
	/// <summary>The default: <c>CINDERELLA exits.</c>, <c>CINDERELLA and BUTTONS exit.</c>, <c>They all exit.</c></summary>
	Modern,

	/// <summary>The classic form: <c>Exit CINDERELLA.</c>, <c>Exeunt CINDERELLA and BUTTONS.</c>, <c>Exeunt.</c></summary>
	Classic
}
