namespace PanoramicData.Screenplay;

/// <summary>A change to a script's source: the characters in a range are replaced with new text.</summary>
public sealed record TextChange
{
	/// <summary>Creates a change.</summary>
	/// <param name="start">The offset of the first character replaced.</param>
	/// <param name="length">The number of characters replaced; zero for an insertion.</param>
	/// <param name="text">The new text; empty for a deletion.</param>
	public TextChange(int start, int length, string text)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(start);
		ArgumentOutOfRangeException.ThrowIfNegative(length);
		ArgumentNullException.ThrowIfNull(text);
		Start = start;
		Length = length;
		Text = text;
	}

	/// <summary>The offset of the first character replaced.</summary>
	public int Start { get; }

	/// <summary>The number of characters replaced.</summary>
	public int Length { get; }

	/// <summary>The new text.</summary>
	public string Text { get; }

	/// <summary>The range replaced, in the source before the change.</summary>
	public TextRange Range => new(Start, Length);

	/// <summary>Applies the change.</summary>
	/// <param name="source">The source before the change.</param>
	/// <returns>The source after the change.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The range does not lie within the source.</exception>
	public string Apply(string source)
	{
		CheckRange(source);
		return string.Concat(source.AsSpan(0, Start), Text, source.AsSpan(Start + Length));
	}

	/// <summary>The change that undoes this one.</summary>
	/// <param name="source">The source before this change.</param>
	/// <returns>A change that, applied to the source after this one, gives back <paramref name="source"/>.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The range does not lie within the source.</exception>
	public TextChange Invert(string source)
	{
		CheckRange(source);
		return new TextChange(Start, Text.Length, source.Substring(Start, Length));
	}

	/// <summary>Applies changes in order, each to the result of the one before.</summary>
	/// <param name="source">The source before the changes.</param>
	/// <param name="changes">The changes.</param>
	/// <returns>The source after the changes.</returns>
	public static string Apply(string source, IReadOnlyList<TextChange> changes)
	{
		ArgumentNullException.ThrowIfNull(changes);
		return changes.Aggregate(source, static (text, change) => change.Apply(text));
	}

	/// <summary>The changes that undo changes applied in order.</summary>
	/// <param name="source">The source before the changes.</param>
	/// <param name="changes">The changes, in the order they apply.</param>
	/// <returns>The undoing changes, in the order they apply: the last change is undone first.</returns>
	public static IReadOnlyList<TextChange> Invert(string source, IReadOnlyList<TextChange> changes)
	{
		ArgumentNullException.ThrowIfNull(changes);
		var inverse = new List<TextChange>(changes.Count);
		var text = source;
		foreach (var change in changes)
		{
			inverse.Add(change.Invert(text));
			text = change.Apply(text);
		}

		inverse.Reverse();
		return inverse;
	}

	private void CheckRange(string source)
	{
		ArgumentNullException.ThrowIfNull(source);
		if (Start + Length > source.Length)
		{
			throw new ArgumentOutOfRangeException(nameof(source), $"The change at {Start} for {Length} characters lies beyond the source's {source.Length}.");
		}
	}
}
