using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class BlockIdTests
{
	private const string _source = "Title: X\n\n.SCENE 1\n\nA door opens.\n\nANA\nHello.\n\nSAM\nGoodbye.";

	[Fact]
	public void Apply_ReadsTheSameBlocksAsAFullParse_ForRandomChanges()
	{
		var random = new TestRandom(405);
		foreach (var source in Scripts.FixtureSources())
		{
			var document = Scripts.Parse(source);
			for (var trial = 0; trial < 200; trial++)
			{
				var change = RandomEdits.Change(random, document.Source);

				var changed = document.Apply(change);

				Scripts.Shapes(changed).Should().Equal(Scripts.Shapes(Scripts.Parse(changed.Source)), "after {0} on {1}", change, document.Source);
				changed.TitlePage.Should().Equal(Scripts.Parse(changed.Source).TitlePage);
				document = (trial + 1) % 20 == 0 ? Scripts.Parse(source) : changed;
			}
		}
	}

	[Fact]
	public void Apply_KeepsIdsUniqueAndNeverReusesThem_ForRandomChanges()
	{
		var random = new TestRandom(410);
		var document = Scripts.Parse(Scripts.Stage);
		var seen = document.Blocks.Select(static block => block.Id).ToHashSet();
		for (var trial = 0; trial < 500; trial++)
		{
			var previous = document;
			document = document.Apply(RandomEdits.Change(random, document.Source));

			document.Blocks.Select(static block => block.Id).Should().OnlyHaveUniqueItems();
			document.Blocks.Should().OnlyContain(block => block.Id.Value < document.NextBlockId);
			var fresh = document.Blocks.Select(static block => block.Id).Where(id => previous.Find(id) is null).ToList();
			fresh.Should().OnlyContain(id => id.Value >= previous.NextBlockId && !seen.Contains(id));
			seen.UnionWith(fresh);
		}
	}

	[Fact]
	public void Apply_ThenTheInverseGivesBackTheSourceAndBlocks_ForRandomChanges()
	{
		var random = new TestRandom(413);
		foreach (var source in Scripts.FixtureSources())
		{
			var document = Scripts.Parse(source);
			for (var trial = 0; trial < 50; trial++)
			{
				var changes = RandomEdits.Changes(random, source, random.Next(1, 5));

				var restored = document.Apply(changes).Apply(TextChange.Invert(source, changes));

				restored.Source.Should().Be(source);
				Scripts.Shapes(restored).Should().Equal(Scripts.Shapes(document));
			}
		}
	}

	[Fact]
	public void Apply_KeepsTheIdsOfUntouchedAndEditedBlocks()
	{
		var document = Scripts.Parse(_source);
		var door = document.Blocks[1];

		var edited = document.Apply(new TextChange(door.Range.Start + 7, 5, "closes"));

		edited.Blocks.Select(static block => block.Id).Should().Equal(document.Blocks.Select(static block => block.Id));
		edited.Blocks[1].Text.Should().Be("A door closes.");
		edited.Blocks[3].Range.Start.Should().Be(document.Blocks[3].Range.Start + 1);
		edited.NextBlockId.Should().Be(document.NextBlockId);
	}

	[Fact]
	public void Apply_GivesTheFirstPartOfASplitTheIdAndTheRestNewIds()
	{
		var document = Scripts.Parse(_source);
		var door = document.Blocks[1];

		var split = document.Apply(new TextChange(door.Range.Start + 6, 1, "\n\nIt "));

		split.Blocks.Select(static block => block.Text).Should().Equal("SCENE 1", "A door", "It opens.", "ANA", "SAM");
		split.Blocks.Select(static block => block.Id.Value).Should().Equal(1, 2, 5, 3, 4);
		split.NextBlockId.Should().Be(6);
	}

	[Fact]
	public void Apply_KeepsTheFirstIdWhenBlocksJoin()
	{
		var document = Scripts.Parse(_source);
		var speech = document.Blocks[2];

		var joined = document.Apply(new TextChange(speech.Range.End, 1, string.Empty));

		joined.Blocks.Select(static block => block.Id.Value).Should().Equal(1, 2, 3);
		joined.Blocks[2].Lines.Select(static line => line.Text).Should().Equal("Hello.", "SAM", "Goodbye.");
	}

	[Fact]
	public void Apply_GivesAnInsertedBlockANewIdAndKeepsTheOthers()
	{
		var document = Scripts.Parse(_source);

		var inserted = document.Apply(new TextChange(document.Blocks[2].Range.Start, 0, "Enter SAM.\n\n"));

		inserted.Blocks.Select(static block => block.Id.Value).Should().Equal(1, 2, 5, 3, 4);
		inserted.Blocks[2].Kind.Should().Be(ScreenplayBlockKind.Entrance);
	}

	[Fact]
	public void Apply_RereadsTheWholeScriptWhenTheTitlePageChanges()
	{
		var document = Scripts.Parse(_source);

		var retitled = document.Apply(new TextChange(7, 1, "Y\nAuthor: Me"));

		retitled.TitlePage.Should().HaveCount(2);
		retitled.Blocks.Select(static block => block.Id).Should().Equal(document.Blocks.Select(static block => block.Id));
	}

	[Fact]
	public void Apply_IsDeterministic()
	{
		var random = new TestRandom(7);
		var changes = RandomEdits.Changes(random, Scripts.Outline, 40);

		var first = Scripts.Parse(Scripts.Outline).Apply(changes);
		var second = Scripts.Parse(Scripts.Outline).Apply(changes);

		first.Blocks.Select(static block => block.Id).Should().Equal(second.Blocks.Select(static block => block.Id));
		first.NextBlockId.Should().Be(second.NextBlockId);
	}

	[Fact]
	public void Reparse_KeepsIdsOfUnchangedBlocksWhereverTheyMove()
	{
		var document = Scripts.Parse(_source);

		var moved = document.Reparse("Title: X\n\nSAM\nGoodbye.\n\n.SCENE 1\n\nA door slams.\n\nNew line.\n\nANA\nHello.");

		moved.Blocks.Select(static block => (block.Text, block.Id.Value)).Should().Equal(("SAM", 4), ("SCENE 1", 1), ("A door slams.", 2), ("New line.", 5), ("ANA", 3));
		moved.NextBlockId.Should().Be(6);
	}

	[Fact]
	public void Reparse_PairsInOrderWhenThereAreTooManyBlocksToMatch()
	{
		var before = string.Join("\n\n", Enumerable.Range(0, 1100).Select(static index => $"Line {index}."));
		var after = string.Join("\n\n", Enumerable.Range(0, 1100).Select(static index => $"Changed {index}."));
		var document = Scripts.Parse(before);

		var reread = document.Reparse(after);

		reread.Blocks.Select(static block => block.Id).Should().Equal(document.Blocks.Select(static block => block.Id));
	}

	[Fact]
	public void Apply_ChecksItsArguments()
	{
		var document = Scripts.Parse(_source);

		FluentActions.Invoking(() => document.Apply((TextChange)null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => document.Apply((IReadOnlyList<TextChange>)null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => document.Apply(new TextChange(_source.Length, 1, "x"))).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => ScreenplayDocument.Restore(_source, null!, 1)).Should().Throw<ArgumentNullException>();
	}
}
