namespace PanoramicData.Screenplay;

/// <summary>A block's identity, which survives edits, moves and new versions of the script.</summary>
/// <param name="Value">The number; ids are given out in increasing order and never reused within a document's history.</param>
public readonly record struct BlockId(int Value)
{
	/// <inheritdoc/>
	public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
