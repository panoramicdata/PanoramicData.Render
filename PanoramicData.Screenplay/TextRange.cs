namespace PanoramicData.Screenplay;

/// <summary>A run of characters in a script's source text.</summary>
/// <param name="Start">The offset of the first character.</param>
/// <param name="Length">The number of characters.</param>
public readonly record struct TextRange(int Start, int Length)
{
	/// <summary>The offset just after the last character.</summary>
	public int End => Start + Length;
}
