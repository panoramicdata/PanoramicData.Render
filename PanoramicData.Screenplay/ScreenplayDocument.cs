namespace PanoramicData.Screenplay;

/// <summary>
/// A script: its Fountain source, title page and blocks, each block with a stable id. A document never changes; applying
/// a text change gives a new document, re-reading only the blocks the change touched.
/// </summary>
public sealed partial class ScreenplayDocument
{
	internal ScreenplayDocument(SourceText text, ParsedTitle title, IReadOnlyList<ScreenplayBlock> blocks, int nextBlockId)
	{
		Text = text;
		Title = title;
		Blocks = blocks;
		NextBlockId = nextBlockId;
	}

	/// <summary>The Fountain source, exactly as given or as changed.</summary>
	public string Source => Text.Source;

	/// <summary>The title page's fields, in order; empty when the script has no title page.</summary>
	public IReadOnlyList<TitlePageField> TitlePage => Title.Fields;

	/// <summary>Where the title page lies in the source, if there is one.</summary>
	public TextRange? TitlePageRange => Title.Range;

	/// <summary>The blocks of the body, in source order.</summary>
	public IReadOnlyList<ScreenplayBlock> Blocks { get; }

	/// <summary>The id the next new block will get. Ids are never reused, so a deleted block's id never returns.</summary>
	public int NextBlockId { get; }

	/// <summary>The characters who speak, in the order they first speak, each under the name of their first cue.</summary>
	public IReadOnlyList<ScreenplayCharacter> Characters => field ??= [.. Blocks
		.Where(static block => block.CharacterKey is not null)
		.DistinctBy(static block => block.CharacterKey)
		.Select(static block => new ScreenplayCharacter(block.CharacterKey!, block.Character!))];

	internal SourceText Text { get; }

	internal ParsedTitle Title { get; }

	/// <summary>Reads a script, giving its blocks ids 1, 2, 3 and so on.</summary>
	/// <param name="source">The Fountain source.</param>
	/// <returns>The document.</returns>
	public static ScreenplayDocument Parse(string source) => Parse(source, CancellationToken.None);

	/// <summary>Reads a script, giving its blocks ids 1, 2, 3 and so on.</summary>
	/// <param name="source">The Fountain source.</param>
	/// <param name="cancellationToken">A token that cancels the reading.</param>
	/// <returns>The document.</returns>
	/// <exception cref="ArgumentException">The source is longer than <see cref="ScreenplayLimits.MaxSourceLength"/>.</exception>
	public static ScreenplayDocument Parse(string source, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(source);
		ScreenplayLimits.Check(source, nameof(source));
		var text = SourceText.Read(source);
		var title = TitlePageReader.Read(text.Lines);
		var blocks = new BlockReader(text, cancellationToken).Read(title.BodyStart, text.Lines.Count);
		var numbered = blocks.Select(static (block, index) => block with { Id = new BlockId(index + 1) }).ToList();
		return new ScreenplayDocument(text, title, numbered, numbered.Count + 1);
	}

	/// <summary>Reads a script whose block ids were kept, such as one loaded from storage, giving its blocks those ids in order.</summary>
	/// <param name="source">The Fountain source.</param>
	/// <param name="blockIds">The id of each block, in order.</param>
	/// <param name="nextBlockId">The id the next new block will get.</param>
	/// <returns>The document.</returns>
	/// <exception cref="ArgumentException">The ids are not one for each block, are repeated, or are not all below <paramref name="nextBlockId"/>.</exception>
	public static ScreenplayDocument Restore(string source, IReadOnlyList<BlockId> blockIds, int nextBlockId)
	{
		ArgumentNullException.ThrowIfNull(blockIds);
		var parsed = Parse(source);
		if (blockIds.Count != parsed.Blocks.Count || blockIds.Distinct().Count() != blockIds.Count || blockIds.Any(id => id.Value >= nextBlockId || id.Value < 1))
		{
			throw new ArgumentException($"Expected {parsed.Blocks.Count} distinct ids from 1 to below {nextBlockId}.", nameof(blockIds));
		}

		var blocks = parsed.Blocks.Select((block, index) => block with { Id = blockIds[index] }).ToList();
		return new ScreenplayDocument(parsed.Text, parsed.Title, blocks, nextBlockId);
	}

	/// <summary>Applies a change and re-reads the blocks it touched. Untouched blocks keep their ids; touched ones keep or get ids as described for <see cref="Reparse"/>.</summary>
	/// <param name="change">The change, against this document's source.</param>
	/// <returns>The changed document.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The change does not lie within the source.</exception>
	/// <exception cref="ArgumentException">The changed source would be longer than <see cref="ScreenplayLimits.MaxSourceLength"/>.</exception>
	public ScreenplayDocument Apply(TextChange change)
	{
		ArgumentNullException.ThrowIfNull(change);
		var source = change.Apply(Source);
		ScreenplayLimits.Check(source, nameof(change));
		return ApplyIncrementally(SourceText.Read(source));
	}

	/// <summary>Applies changes in order, each to the result of the one before.</summary>
	/// <param name="changes">The changes.</param>
	/// <returns>The changed document.</returns>
	public ScreenplayDocument Apply(IReadOnlyList<TextChange> changes)
	{
		ArgumentNullException.ThrowIfNull(changes);
		return changes.Aggregate(this, static (document, change) => document.Apply(change));
	}

	/// <summary>
	/// Reads a new version of the whole source, carrying ids over. A block whose text is unchanged keeps its id; between
	/// unchanged blocks, old and new blocks are paired in order, so an edited block keeps its id and the first part of a
	/// split block keeps the id of the whole; any other new block gets a new id.
	/// </summary>
	/// <param name="source">The new source.</param>
	/// <returns>The new document.</returns>
	public ScreenplayDocument Reparse(string source)
	{
		var parsed = Parse(source);
		var assigner = new BlockIdAssigner(Source, source, NextBlockId);
		var blocks = assigner.Assign(Blocks, parsed.Blocks);
		return new ScreenplayDocument(parsed.Text, parsed.Title, blocks, assigner.NextId);
	}

	/// <summary>The block with an id, if the document has it.</summary>
	/// <param name="id">The id.</param>
	/// <returns>The block, or <see langword="null"/>.</returns>
	public ScreenplayBlock? Find(BlockId id) => Blocks.FirstOrDefault(block => block.Id == id);
}
