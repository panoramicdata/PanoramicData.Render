namespace PanoramicData.Screenplay;

/// <summary>A line of source as the parser reads it.</summary>
/// <param name="Start">The offset of the line's first character in the source.</param>
/// <param name="Length">The number of source characters before the line ending, boneyard and notes included.</param>
/// <param name="Text">The line without its boneyard and notes.</param>
internal readonly record struct SourceLine(int Start, int Length, string Text)
{
	public int End => Start + Length;
}
