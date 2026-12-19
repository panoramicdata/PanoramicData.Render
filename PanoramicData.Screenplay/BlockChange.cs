namespace PanoramicData.Screenplay;

/// <summary>How a block differs between two versions of a script.</summary>
[Flags]
public enum BlockChange
{
	/// <summary>The block is the same in both.</summary>
	None = 0,

	/// <summary>The block is only in the later version.</summary>
	Added = 1,

	/// <summary>The block is only in the earlier version.</summary>
	Removed = 2,

	/// <summary>The block is in both, in a different place relative to the others.</summary>
	Moved = 4,

	/// <summary>The block is in both, with different content.</summary>
	Changed = 8
}
