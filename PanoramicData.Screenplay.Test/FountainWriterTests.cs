using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class FountainWriterTests
{
	public static TheoryData<int> FixtureIndexes() => [.. Enumerable.Range(0, Scripts.FixtureSources().Count())];

	[Theory]
	[MemberData(nameof(FixtureIndexes))]
	public void Write_ReadsBackAsTheSameBlocksAndTitlePage(int fixture)
	{
		var document = Scripts.Parse(Scripts.FixtureSources().ElementAt(fixture));

		var written = Scripts.Parse(FountainWriter.Write(document));

		written.TitlePage.Should().Equal(document.TitlePage);
		written.Blocks.Select(Scripts.Content).Should().Equal(document.Blocks.Select(Scripts.Content));
	}

	[Theory]
	[MemberData(nameof(FixtureIndexes))]
	public void Write_IsAFixedPoint(int fixture)
	{
		var once = FountainWriter.Write(Scripts.Parse(Scripts.FixtureSources().ElementAt(fixture)));

		FountainWriter.Write(Scripts.Parse(once)).Should().Be(once);
	}

	[Fact]
	public void Write_EmitsTheRenderDialect()
	{
		var written = FountainWriter.Write(Scripts.Parse(Scripts.Outline));

		written.Should().Be("""
			Title: The Test
			Credit: Written by
			Author: Someone

			>Act One<

			.The kitchen

			INT. KITCHEN - NIGHT

			A small kitchen.  MOTHER stirs a pot.

			MOTHER (V.O.)
			(quietly)
			Is that you?
			(louder)
			Is that you, Jack?

			JACK ^
			It is.

			CUT TO:

			===

			= Jack and Mother argue about the cow.

			@McCLANE
			Yippee.

			>Act Two<

			.THE GARDEN

			>THE END<

			""".ReplaceLineEndings("\n"));
	}

	[Fact]
	public void Write_MarksWhatWouldOtherwiseReadAsSomethingElse()
	{
		const string source = "Title: X\nContact:\n   a@example.com\n   b@example.com\nNotes:\n\n!SAM\nnot a speech\n\n@Jo (V.O.)\nHi.\n  \nAgain.\n\n> FADE TO BLACK\n\n# Prologue\n\n## .hidden\n\n.\n\n=\n\n[[A note]]\n\n!INT. HOUSE - DAY";

		var written = FountainWriter.Write(Scripts.Parse(source));

		written.Should().Be("Title: X\nContact: a@example.com\n   b@example.com\nNotes:\n\n!SAM\nnot a speech\n\n@Jo (V.O.)\nHi.\n  \nAgain.\n\n>FADE TO BLACK\n\n# Prologue\n\n## .hidden\n\n## \n\n[[A note]]\n\n!INT. HOUSE - DAY\n");
	}

	[Theory]
	[InlineData("HAMLET: To be.\n\nSAM\nHi.", "!HAMLET: To be.")]
	[InlineData("\n\nANA:\nWell?", "@ANA:")]
	[InlineData("\n\nINT HOUSE: NIGHT\n\nSAM\nHi.", ".INT HOUSE: NIGHT")]
	public void Write_KeepsAFirstBlockFromReadingAsATitlePage(string source, string firstLine)
	{
		var document = Scripts.Parse(source);
		if (document.TitlePage.Count > 0)
		{
			document = document.Reparse("\n\n" + source);
		}

		var written = FountainWriter.Write(document);

		written.Split('\n')[0].Should().Be(firstLine);
		Scripts.Parse(written).Blocks.Select(Scripts.Content).Should().Equal(document.Blocks.Select(Scripts.Content));
	}

	[Fact]
	public void Write_ChecksItsArgument()
	{
		FluentActions.Invoking(static () => FountainWriter.Write(null!)).Should().Throw<ArgumentNullException>();
	}
}
