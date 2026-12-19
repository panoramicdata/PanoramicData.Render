namespace PanoramicData.Screenplay;

/// <summary>A block that differs between two versions of a script.</summary>
/// <param name="Change">How it differs; a block can be both moved and changed.</param>
/// <param name="Before">The block in the earlier version, unless it was added.</param>
/// <param name="After">The block in the later version, unless it was removed.</param>
public sealed record BlockDifference(BlockChange Change, ScreenplayBlock? Before, ScreenplayBlock? After);
