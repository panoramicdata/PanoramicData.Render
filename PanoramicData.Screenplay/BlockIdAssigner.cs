namespace PanoramicData.Screenplay;

/// <summary>
/// Carries block ids from one reading of a script to the next. A block whose text is unchanged keeps its id, wherever it
/// moved within the run compared. Between unchanged blocks, the remaining old and new blocks are paired in order, so an
/// edited block keeps its id and the first part of a split block keeps the id of the whole. Any new block left over gets a
/// new id. The same readings always give the same ids.
/// </summary>
internal sealed class BlockIdAssigner(string oldSource, string newSource, int nextId)
{
	// Above this many block pairs, unchanged blocks are matched by text alone, without keeping their order.
	private const int _maximumComparisons = 1_000_000;

	private IReadOnlyList<ScreenplayBlock> _old = [];
	private IReadOnlyList<ScreenplayBlock> _new = [];
	private BlockId?[] _ids = [];
	private bool[] _used = [];

	public int NextId { get; private set; } = nextId;

	public List<ScreenplayBlock> Assign(IReadOnlyList<ScreenplayBlock> oldBlocks, IReadOnlyList<ScreenplayBlock> newBlocks)
	{
		(_old, _new) = (oldBlocks, newBlocks);
		_ids = new BlockId?[newBlocks.Count];
		_used = new bool[oldBlocks.Count];
		var prefix = MatchPrefix();
		var suffix = MatchSuffix(prefix);

		var anchors = Anchors(prefix, _old.Count - suffix, prefix, _new.Count - suffix);
		anchors.ForEach(anchor => Match(anchor.Old, anchor.New));
		MatchMoved(prefix, _old.Count - suffix, _new.Count - suffix);
		anchors.Add((_old.Count - suffix, _new.Count - suffix));
		PairBetween(prefix, anchors);
		return [.. _new.Select((block, index) => block with { Id = _ids[index] ?? new BlockId(NextId++) })];
	}

	// Matches the unchanged blocks at the start; returns how many.
	private int MatchPrefix()
	{
		var prefix = 0;
		while (prefix < _old.Count && prefix < _new.Count && Same(prefix, prefix))
		{
			Match(prefix, prefix++);
		}

		return prefix;
	}

	// Matches the unchanged blocks at the end, short of the prefix; returns how many.
	private int MatchSuffix(int prefix)
	{
		var suffix = 0;
		while (suffix < _old.Count - prefix && suffix < _new.Count - prefix && Same(_old.Count - suffix - 1, _new.Count - suffix - 1))
		{
			suffix++;
			Match(_old.Count - suffix, _new.Count - suffix);
		}

		return suffix;
	}

	private void Match(int oldIndex, int newIndex)
	{
		_ids[newIndex] = _old[oldIndex].Id;
		_used[oldIndex] = true;
	}

	private bool Same(int oldIndex, int newIndex)
	{
		var (before, after) = (_old[oldIndex], _new[newIndex]);
		return before.Kind == after.Kind && before.Range.Length == after.Range.Length
			&& string.CompareOrdinal(oldSource, before.Range.Start, newSource, after.Range.Start, before.Range.Length) == 0;
	}

	// Unchanged blocks in order (a longest common subsequence), as (old, new) index pairs.
	private List<(int Old, int New)> Anchors(int oldFrom, int oldTo, int newFrom, int newTo)
	{
		var rows = oldTo - oldFrom;
		var columns = newTo - newFrom;
		if (rows == 0 || columns == 0 || (long)rows * columns > _maximumComparisons)
		{
			return [];
		}

		var lengths = new int[rows + 1, columns + 1];
		for (var row = rows - 1; row >= 0; row--)
		{
			for (var column = columns - 1; column >= 0; column--)
			{
				lengths[row, column] = Same(oldFrom + row, newFrom + column)
					? lengths[row + 1, column + 1] + 1
					: Math.Max(lengths[row + 1, column], lengths[row, column + 1]);
			}
		}

		return Walk(lengths, oldFrom, newFrom);
	}

	private static List<(int Old, int New)> Walk(int[,] lengths, int oldFrom, int newFrom)
	{
		var anchors = new List<(int Old, int New)>();
		int row = 0, column = 0;
		while (row < lengths.GetLength(0) - 1 && column < lengths.GetLength(1) - 1)
		{
			if (lengths[row, column] == lengths[row + 1, column])
			{
				row++;
			}
			else if (lengths[row, column] == lengths[row, column + 1])
			{
				column++;
			}
			else
			{
				anchors.Add((oldFrom + row++, newFrom + column++));
			}
		}

		return anchors;
	}

	// Unchanged blocks that moved out of order: each new block takes the first unused old block with the same text.
	private void MatchMoved(int from, int oldTo, int newTo)
	{
		var unused = new Dictionary<(ScreenplayBlockKind, string), Queue<int>>();
		for (var index = from; index < oldTo; index++)
		{
			if (!_used[index])
			{
				var key = (_old[index].Kind, oldSource.Substring(_old[index].Range.Start, _old[index].Range.Length));
				unused.TryAdd(key, new Queue<int>());
				unused[key].Enqueue(index);
			}
		}

		for (var index = from; index < newTo && unused.Count > 0; index++)
		{
			var key = (_new[index].Kind, newSource.Substring(_new[index].Range.Start, _new[index].Range.Length));
			if (_ids[index] is null && unused.TryGetValue(key, out var queue) && queue.TryDequeue(out var oldIndex))
			{
				Match(oldIndex, index);
			}
		}
	}

	// Between consecutive anchors (the last is the end of the run), pairs the blocks still without a match in order.
	private void PairBetween(int start, List<(int Old, int New)> anchors)
	{
		var (oldAt, newAt) = (start, start);
		foreach (var (oldEnd, newEnd) in anchors)
		{
			var olds = Enumerable.Range(oldAt, oldEnd - oldAt).Where(index => !_used[index]);
			var news = Enumerable.Range(newAt, newEnd - newAt).Where(index => _ids[index] is null);
			foreach (var (oldIndex, newIndex) in olds.Zip(news).ToList())
			{
				Match(oldIndex, newIndex);
			}

			(oldAt, newAt) = (oldEnd + 1, newEnd + 1);
		}
	}
}
