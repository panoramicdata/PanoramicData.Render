using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class ScreenplayComparerTests
{
	private const string _source = "Title: X\n\n.SCENE 1\n\nA door opens.\n\nANA\nHello.\n\nSAM\nGoodbye.\n\nANA exits.";

	[Fact]
	public void Compare_FindsNothingBetweenEqualVersions()
	{
		var document = Scripts.Parse(_source);

		ScreenplayComparer.Compare(document, document.Apply(new TextChange(0, 0, string.Empty))).Should().BeEmpty();
	}

	[Fact]
	public void Compare_FindsAddedRemovedAndChangedBlocks()
	{
		var before = Scripts.Parse(_source);
		var after = before.Reparse("Title: X\n\n.SCENE 1\n\nA door slams.\n\nANA\nHello.\n\nBlackout.\n\nANA exits.");

		var differences = ScreenplayComparer.Compare(before, after);

		differences.Select(static difference => (difference.Change, difference.Before?.Text, difference.After?.Text)).Should().Equal(
			(BlockChange.Changed, "A door opens.", "A door slams."),
			(BlockChange.Changed, "SAM", "Blackout."));
		var removed = ScreenplayComparer.Compare(before, before.Reparse("Title: X\n\n.SCENE 1\n\nANA exits."));
		removed.Select(static difference => (difference.Change, difference.Before?.Text)).Should().Equal(
			(BlockChange.Removed, "A door opens."),
			(BlockChange.Removed, "ANA"),
			(BlockChange.Removed, "SAM"));
		var added = ScreenplayComparer.Compare(before, before.Apply(new TextChange(_source.Length, 0, "\n\nBlackout.")));
		added.Should().ContainSingle().Which.Should().Match<BlockDifference>(static difference => difference.Change == BlockChange.Added && difference.Before == null && difference.After!.Text == "Blackout.");
	}

	[Fact]
	public void Compare_PutsARemovedBlockBeforeTheBlockThatFollowedIt()
	{
		var before = Scripts.Parse(_source);
		var after = before.Reparse("Title: X\n\n.SCENE 1\n\nANA\nHello.\n\nSAM\nGoodbye.\n\nANA exits.\n\nBlackout.");

		var differences = ScreenplayComparer.Compare(before, after);

		differences.Select(static difference => difference.Change).Should().Equal(BlockChange.Removed, BlockChange.Added);
		differences[0].Before!.Text.Should().Be("A door opens.");
	}

	[Fact]
	public void Compare_FindsMovedBlocks_AndBlocksBothMovedAndChanged()
	{
		var before = Scripts.Parse(_source);
		var sam = before.Blocks[3];
		var moved = before.Reparse("Title: X\n\nSAM\nGoodbye.\n\n.SCENE 1\n\nA door opens.\n\nANA\nHello.\n\nANA exits.");
		var changed = moved.Apply(new TextChange(moved.Blocks[0].Range.Start + 4, 8, "Farewell."));

		ScreenplayComparer.Compare(before, moved).Should().ContainSingle().Which.Should().Be(new BlockDifference(BlockChange.Moved, sam, moved.Blocks[0]));
		ScreenplayComparer.Compare(before, changed).Should().ContainSingle().Which.Change.Should().Be(BlockChange.Moved | BlockChange.Changed);
	}

	[Fact]
	public void Compare_ComparesSpeakersByKey()
	{
		var before = Scripts.Parse(_source);
		var recased = before.Apply(new TextChange(before.Blocks[2].Range.Start, 3, "@Ana"));
		var extended = before.Apply(new TextChange(before.Blocks[2].Range.Start + 3, 0, " (V.O.)"));
		var dual = before.Apply(new TextChange(before.Blocks[2].Range.Start + 3, 0, " ^"));

		ScreenplayComparer.Compare(before, recased).Should().BeEmpty();
		ScreenplayComparer.Compare(before, extended).Should().ContainSingle().Which.Change.Should().Be(BlockChange.Changed);
		ScreenplayComparer.Compare(before, dual).Should().ContainSingle().Which.Change.Should().Be(BlockChange.Changed);
	}

	[Fact]
	public void Compare_TreatsARenamedCharacterAsTheSame()
	{
		var before = Scripts.Parse(_source);
		var renamed = before.Reparse(_source.Replace("ANA", "CINDERS", StringComparison.Ordinal));
		var keys = new Dictionary<string, string> { ["ANA"] = "CINDERS" };

		ScreenplayComparer.Compare(before, renamed).Select(static difference => difference.After!.Text).Should().Equal("CINDERS", "CINDERS exits.");
		ScreenplayComparer.Compare(before, renamed, keys).Should().BeEmpty();
	}

	[Fact]
	public void Compare_SeesAChangedKindAsAChange()
	{
		var before = Scripts.Parse("Title: X\n\nANA exits.");
		var after = before.Apply(new TextChange(10, 0, "!"));

		after.Blocks[0].Kind.Should().Be(ScreenplayBlockKind.Exit);
		var direction = before.Apply(new TextChange(19, 0, " slowly"));

		direction.Blocks[0].Kind.Should().Be(ScreenplayBlockKind.Direction);
		ScreenplayComparer.Compare(before, direction).Should().ContainSingle().Which.Change.Should().Be(BlockChange.Changed);
	}

	[Fact]
	public void Compare_ListsEveryBlockWhenNoneAreShared()
	{
		var empty = Scripts.Parse(string.Empty);
		var full = empty.Apply(new TextChange(0, 0, "ANA\nHello.\n\nANA exits."));

		ScreenplayComparer.Compare(empty, full).Select(static difference => difference.Change).Should().Equal(BlockChange.Added, BlockChange.Added);
		ScreenplayComparer.Compare(full, empty).Select(static difference => difference.Change).Should().Equal(BlockChange.Removed, BlockChange.Removed);
	}

	[Fact]
	public void Compare_ChecksItsArguments()
	{
		var document = Scripts.Parse(_source);

		FluentActions.Invoking(() => ScreenplayComparer.Compare(null!, document)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => ScreenplayComparer.Compare(document, null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => ScreenplayComparer.Compare(document, document, null!)).Should().Throw<ArgumentNullException>();
	}
}
