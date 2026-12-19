namespace PanoramicData.Screenplay;

/// <summary>
/// Compares two versions of a script block by block, matching blocks by id, so compare versions of one document's
/// history (see <see cref="ScreenplayDocument.Apply(TextChange)"/> and <see cref="ScreenplayDocument.Reparse"/>).
/// Speakers are compared by character key, so a cue written differently for the same character is no change.
/// </summary>
public static class ScreenplayComparer
{
	/// <summary>The blocks that differ, in the later version's order, with each removed block before the block that follows it in the earlier version.</summary>
	/// <param name="before">The earlier version.</param>
	/// <param name="after">The later version.</param>
	/// <returns>The differences; empty when the versions match.</returns>
	public static IReadOnlyList<BlockDifference> Compare(ScreenplayDocument before, ScreenplayDocument after) =>
		Compare(before, after, new Dictionary<string, string>(StringComparer.Ordinal));

	/// <summary>The blocks that differ, treating renamed characters as the same character.</summary>
	/// <param name="before">The earlier version.</param>
	/// <param name="after">The later version.</param>
	/// <param name="renamedCharacters">Each renamed character's key in the earlier version, mapped to its key in the later.</param>
	/// <returns>The differences, ordered as for <see cref="Compare(ScreenplayDocument, ScreenplayDocument)"/>.</returns>
	public static IReadOnlyList<BlockDifference> Compare(ScreenplayDocument before, ScreenplayDocument after, IReadOnlyDictionary<string, string> renamedCharacters)
	{
		ArgumentNullException.ThrowIfNull(before);
		ArgumentNullException.ThrowIfNull(after);
		ArgumentNullException.ThrowIfNull(renamedCharacters);
		var earlier = before.Blocks.ToDictionary(static block => block.Id);
		var later = after.Blocks.ToDictionary(static block => block.Id);
		var moved = Moved(before.Blocks, after.Blocks);
		var removed = RemovedByFollower(before.Blocks, later, out var trailing);
		var differences = new List<BlockDifference>();
		foreach (var block in after.Blocks)
		{
			differences.AddRange(removed.GetValueOrDefault(block.Id, []));
			var change = earlier.TryGetValue(block.Id, out var old)
				? (moved.Contains(block.Id) ? BlockChange.Moved : BlockChange.None) | (BlockContent.Same(old, block, renamedCharacters) ? BlockChange.None : BlockChange.Changed)
				: BlockChange.Added;
			if (change != BlockChange.None)
			{
				differences.Add(new BlockDifference(change, old, block));
			}
		}

		differences.AddRange(trailing);
		return differences;
	}

	// Removed blocks, grouped under the next earlier block that survives; those after the last survivor are trailing.
	private static Dictionary<BlockId, List<BlockDifference>> RemovedByFollower(IReadOnlyList<ScreenplayBlock> blocks, Dictionary<BlockId, ScreenplayBlock> later, out List<BlockDifference> trailing)
	{
		var grouped = new Dictionary<BlockId, List<BlockDifference>>();
		var pending = new List<BlockDifference>();
		foreach (var block in blocks)
		{
			if (!later.ContainsKey(block.Id))
			{
				pending.Add(new BlockDifference(BlockChange.Removed, block, null));
			}
			else if (pending.Count > 0)
			{
				grouped[block.Id] = pending;
				pending = [];
			}
		}

		trailing = pending;
		return grouped;
	}

	// The blocks in both versions that are not in the longest run kept in the same order.
	private static HashSet<BlockId> Moved(IReadOnlyList<ScreenplayBlock> blocks, IReadOnlyList<ScreenplayBlock> laterBlocks)
	{
		var laterIndex = new Dictionary<BlockId, int>(laterBlocks.Count);
		for (var index = 0; index < laterBlocks.Count; index++)
		{
			laterIndex[laterBlocks[index].Id] = index;
		}

		var common = blocks.Where(block => laterIndex.ContainsKey(block.Id)).Select(static block => block.Id).ToList();
		var kept = LongestIncreasing(common.Select(id => laterIndex[id]).ToList());
		var moved = new HashSet<BlockId>(common);
		foreach (var position in kept)
		{
			moved.Remove(common[position]);
		}

		return moved;
	}

	// The positions of a longest strictly increasing subsequence, by patience sorting.
	private static List<int> LongestIncreasing(List<int> values)
	{
		var tails = new List<int>();
		var previous = new int[values.Count];
		for (var index = 0; index < values.Count; index++)
		{
			var low = 0;
			var high = tails.Count;
			while (low < high)
			{
				var middle = (low + high) / 2;
				if (values[tails[middle]] < values[index])
				{
					low = middle + 1;
				}
				else
				{
					high = middle;
				}
			}

			previous[index] = low > 0 ? tails[low - 1] : -1;
			if (low == tails.Count)
			{
				tails.Add(index);
			}
			else
			{
				tails[low] = index;
			}
		}

		var result = new List<int>();
		for (var at = tails.Count > 0 ? tails[^1] : -1; at >= 0; at = previous[at])
		{
			result.Add(at);
		}

		return result;
	}
}
