using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class FountainParserTests
{
	[Fact]
	public void Parse_ReadsAStagePlayInTheRenderDialect()
	{
		var document = Scripts.Parse(Scripts.Stage);

		document.TitlePage.Should().Equal(new TitlePageField("Title", "A Small Light"), new TitlePageField("Author", "Jules Poster"));
		document.Blocks.Select(static block => (block.Kind, block.Form, block.Text)).Should().Equal(
			(ScreenplayBlockKind.Direction, FountainForm.Centered, "CHARACTERS"),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "ANA - the caretaker"),
			(ScreenplayBlockKind.Act, FountainForm.Centered, "ACT I"),
			(ScreenplayBlockKind.Scene, FountainForm.Heading, "SCENE 1"),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "A light glows in the window."),
			(ScreenplayBlockKind.Entrance, FountainForm.Action, "Enter ANA and SAM."),
			(ScreenplayBlockKind.Speech, FountainForm.Dialogue, "ANA"),
			(ScreenplayBlockKind.Speech, FountainForm.Dialogue, "SAM"),
			(ScreenplayBlockKind.Exit, FountainForm.Action, "ANA exits."),
			(ScreenplayBlockKind.Interval, FountainForm.Centered, "INTERVAL"),
			(ScreenplayBlockKind.Scene, FountainForm.Heading, "SCENE 2"),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "A door closes."),
			(ScreenplayBlockKind.EndOf, FountainForm.Centered, "END OF ACT I"));
		document.Blocks.Select(static block => block.Id.Value).Should().Equal(Enumerable.Range(1, 13));
		document.NextBlockId.Should().Be(14);
		document.Blocks[5].CharacterKeys.Should().Equal("ANA", "SAM");
		document.Blocks[8].CharacterKeys.Should().Equal("ANA");
		document.Blocks[6].Lines.Should().Equal(new SpeechLine("(quietly)", true), new SpeechLine("I found the key.", false));
		document.Characters.Should().Equal(new ScreenplayCharacter("ANA", "ANA"), new ScreenplayCharacter("SAM", "SAM"));
	}

	[Fact]
	public void Parse_GivesEachBlockTheRangeOfItsLinesInTheSource()
	{
		var document = Scripts.Parse(Scripts.Stage);

		foreach (var block in document.Blocks)
		{
			var text = document.Source.Substring(block.Range.Start, block.Range.Length);
			text.Should().NotStartWith("\n").And.NotEndWith("\n");
			if (block.Form == FountainForm.Dialogue)
			{
				text.Should().Contain(block.Lines[^1].Text);
			}
			else
			{
				text.Should().Contain(block.Text);
			}
		}

		var speech = document.Blocks[6];
		document.Source.Substring(speech.Range.Start, speech.Range.Length).Should().Be("@ANA\n(quietly)\nI found the key.");
		document.TitlePageRange.Should().Be(new TextRange(0, "Title: A Small Light\nAuthor: Jules Poster".Length));
	}

	[Fact]
	public void Parse_SkipsByteOrderMarksAndAcceptsEveryLineEnding()
	{
		const string source = "\uFEFFTitle: Mixed\r\n\r\nSAM\rHello.\u2028Again.\n\nA door\u0085closes.\fThen opens.\u2029And shuts.";

		var document = Scripts.Parse(source);

		document.TitlePage.Should().ContainSingle().Which.Should().Be(new TitlePageField("Title", "Mixed"));
		document.TitlePageRange!.Value.Start.Should().Be(1);
		document.Blocks.Should().HaveCount(2);
		document.Blocks[0].Lines.Select(static line => line.Text).Should().Equal("Hello.", "Again.");
		document.Blocks[1].Text.Should().Be("A door\ncloses.\nThen opens.\nAnd shuts.");
		document.Source.Should().Be(source);
	}

	[Fact]
	public void Parse_AcceptsATitlePageAfterBlankLinesWhenItsKeyIsKnown()
	{
		var known = Scripts.Parse("\n\nTitle: Late\nAuthor: Someone\n\nSAM\nHello.");
		var unknown = Scripts.Parse("\n\nHAMLET: To be.\n\nSAM\nHello.");
		var first = Scripts.Parse("HAMLET: To be.\n\nSAM\nHello.");

		known.TitlePage.Select(static field => field.Key).Should().Equal("Title", "Author");
		known.Blocks.Should().ContainSingle().Which.Kind.Should().Be(ScreenplayBlockKind.Speech);
		unknown.TitlePage.Should().BeEmpty();
		unknown.Blocks.Select(static block => block.Text).Should().Equal("HAMLET: To be.", "SAM");
		first.TitlePage.Should().ContainSingle().Which.Should().Be(new TitlePageField("HAMLET", "To be."));
	}

	[Fact]
	public void Parse_JoinsTitleContinuationsAndLeavesAnOpeningTransitionInTheBody()
	{
		var titled = Scripts.Parse("Title: Small Things\nContact:\n    hello@example.com\n\tsecond line\n\nCUT TO:");
		var untitled = Scripts.Parse("CUT TO:\n\nEXT. HILL - DAY");

		titled.TitlePage[1].Should().Be(new TitlePageField("Contact", "hello@example.com\nsecond line"));
		untitled.TitlePage.Should().BeEmpty();
		untitled.Blocks.Select(static block => (block.Form, block.Text)).Should().Equal((FountainForm.Transition, "CUT TO:"), (FountainForm.Heading, "EXT. HILL - DAY"));
	}

	[Fact]
	public void Parse_ReadsSpeechCuesExtensionsAndDualDialogue()
	{
		var document = Scripts.Parse("@McCLANE\nYippee.\n\nMOTHER (V.O.) (CONT'D)\n(quietly)\nIs that you?\n  \nStill me.\n\nJACK ^\nIt is.\n\n@Jo\nHi.");

		var mcclane = document.Blocks[0];
		mcclane.Cue.Should().Be("McCLANE");
		mcclane.CharacterKey.Should().Be("MCCLANE");
		var mother = document.Blocks[1];
		mother.Character.Should().Be("MOTHER");
		mother.Extension.Should().Be("(V.O.) (CONT'D)");
		mother.Lines.Should().Equal(new SpeechLine("(quietly)", true), new SpeechLine("Is that you?", false), new SpeechLine(string.Empty, false), new SpeechLine("Still me.", false));
		document.Blocks[2].IsDualDialogue.Should().BeTrue();
		document.Blocks[2].Cue.Should().Be("JACK");
		document.Blocks[3].CharacterKey.Should().Be("JO");
		document.Characters.Select(static character => character.Name).Should().Equal("McCLANE", "MOTHER", "JACK", "Jo");
	}

	[Theory]
	[InlineData("lower case cue\nnot dialogue")]
	[InlineData("INT. HOUSE - DAY\nA heading is not a cue.")]
	[InlineData("CUT TO:\nNor is a transition.")]
	[InlineData("!SAM\nForced action.")]
	public void Parse_DoesNotTakeTheseLinesForACue(string source)
	{
		Scripts.Parse("Title: X\n\n" + source).Blocks.Should().ContainSingle().Which.Form.Should().Be(FountainForm.Action);
	}

	[Fact]
	public void Parse_ReadsSectionsSynopsesAndWholeLineNotesAsOutline()
	{
		var document = Scripts.Parse("Title: X\n\n# Act One\n## The kitchen\n### A moment\n= Jack argues.\n\n[[A note\nover two lines]]\n\n=\n\nA kitchen. [[inline]] Pots.\n\n[[one]] [[two]]");

		document.Blocks.Select(static block => (block.Kind, block.Form, block.Text, block.SectionDepth)).Should().Equal(
			(ScreenplayBlockKind.Act, FountainForm.Section, "Act One", 1),
			(ScreenplayBlockKind.Scene, FountainForm.Section, "The kitchen", 2),
			(ScreenplayBlockKind.Scene, FountainForm.Section, "A moment", 3),
			(ScreenplayBlockKind.Note, FountainForm.Synopsis, "Jack argues.", 0),
			(ScreenplayBlockKind.Note, FountainForm.Note, "A note\nover two lines", 0),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "A kitchen.  Pots.", 0));
	}

	[Fact]
	public void Parse_LeavesOutTheBoneyardAndJoinsTheLinesAroundIt()
	{
		var document = Scripts.Parse("Title: X\n\nSAM\n/* gone\n*/Hello.\n\nA [/* split */[note]] here.\n\nAll /* to the end");

		document.Blocks.Select(static block => block.Text).Should().Equal("SAM", "A  here.", "All");
		document.Blocks[0].Lines.Should().ContainSingle().Which.Text.Should().Be("Hello.");
		document.Blocks[0].Range.Length.Should().Be("SAM\n/* gone\n*/Hello.".Length);
	}

	[Fact]
	public void Parse_ReadsHeadingsTransitionsLyricsAndPageBreaks()
	{
		var document = Scripts.Parse("Title: X\n\n.SCENE 1 #1#\n\nINT KITCHEN - NIGHT\n\nint./ext. car - day\n\n..not a heading\n\n> FADE TO BLACK\n\nSMASH TO:\n\nFADE OUT.\n\n~First\n~Second\nNot a lyric.\n\n===\n\n>CURTAIN<\n\n>THE END<\n\n>ACT 2<\n\n>TEASER<");

		document.Blocks.Select(static block => (block.Kind, block.Form, block.Text)).Should().Equal(
			(ScreenplayBlockKind.Scene, FountainForm.Heading, "SCENE 1"),
			(ScreenplayBlockKind.Scene, FountainForm.Heading, "INT KITCHEN - NIGHT"),
			(ScreenplayBlockKind.Scene, FountainForm.Heading, "int./ext. car - day"),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "..not a heading"),
			(ScreenplayBlockKind.Direction, FountainForm.Transition, "FADE TO BLACK"),
			(ScreenplayBlockKind.Direction, FountainForm.Transition, "SMASH TO:"),
			(ScreenplayBlockKind.Direction, FountainForm.Transition, "FADE OUT."),
			(ScreenplayBlockKind.Song, FountainForm.Lyric, "First\nSecond"),
			(ScreenplayBlockKind.Direction, FountainForm.Action, "Not a lyric."),
			(ScreenplayBlockKind.PageBreak, FountainForm.PageBreak, string.Empty),
			(ScreenplayBlockKind.EndOf, FountainForm.Centered, "CURTAIN"),
			(ScreenplayBlockKind.EndOf, FountainForm.Centered, "THE END"),
			(ScreenplayBlockKind.Act, FountainForm.Centered, "ACT 2"),
			(ScreenplayBlockKind.Act, FountainForm.Centered, "TEASER"));
	}

	[Theory]
	[InlineData("Enter CINDERELLA.", ScreenplayBlockKind.Entrance, "CINDERELLA")]
	[InlineData("Exit CINDERELLA.", ScreenplayBlockKind.Exit, "CINDERELLA")]
	[InlineData("Exeunt CINDERELLA, BUTTONS and DANDINI.", ScreenplayBlockKind.Exit, "CINDERELLA/BUTTONS/DANDINI")]
	[InlineData("Exeunt.", ScreenplayBlockKind.Exit, "")]
	[InlineData("Exeunt omnes.", ScreenplayBlockKind.Exit, "")]
	[InlineData("CINDERELLA enters.", ScreenplayBlockKind.Entrance, "CINDERELLA")]
	[InlineData("CINDERELLA & BUTTONS enter.", ScreenplayBlockKind.Entrance, "CINDERELLA/BUTTONS")]
	[InlineData("CINDERELLA and BUTTONS exit.", ScreenplayBlockKind.Exit, "CINDERELLA/BUTTONS")]
	[InlineData("They all exit.", ScreenplayBlockKind.Exit, "")]
	[InlineData("The door exits.", ScreenplayBlockKind.Direction, "")]
	[InlineData("Exit stage left.", ScreenplayBlockKind.Direction, "")]
	[InlineData("CINDERELLA enters the ballroom.", ScreenplayBlockKind.Direction, "")]
	public void Parse_ReadsEntrancesAndExitsInEitherConvention(string direction, ScreenplayBlockKind kind, string keys)
	{
		var block = Scripts.Parse("Title: X\n\n" + direction).Blocks.Should().ContainSingle().Subject;

		block.Kind.Should().Be(kind);
		string.Join('/', block.CharacterKeys).Should().Be(keys);
	}

	[Fact]
	public void Parse_KeepsActionLinesAsWrittenAndForcedMarksOnlyAtTheStart()
	{
		var document = Scripts.Parse("Title: X\n\n   Indented action.  \nSecond line.\n!Kept mark\n\n!ANNOUNCEMENT");

		document.Blocks.Select(static block => block.Text).Should().Equal("   Indented action.\nSecond line.\n!Kept mark", "ANNOUNCEMENT");
	}

	[Fact]
	public void Parse_ReadsAnEmptySource()
	{
		var document = Scripts.Parse(string.Empty);

		document.Blocks.Should().BeEmpty();
		document.TitlePage.Should().BeEmpty();
		document.TitlePageRange.Should().BeNull();
		document.NextBlockId.Should().Be(1);
	}

	[Fact]
	public void Parse_HonoursCancellationAndChecksItsArguments()
	{
		var act = () => ScreenplayDocument.Parse(Scripts.Stage, new CancellationToken(true));
		act.Should().Throw<OperationCanceledException>();
		FluentActions.Invoking(static () => Scripts.Parse(null!)).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void Parse_RefusesASourceLongerThanTheLimit()
	{
		var tooLong = new string('a', ScreenplayLimits.MaxSourceLength + 1);

		FluentActions.Invoking(() => Scripts.Parse(tooLong)).Should().Throw<ArgumentException>().WithParameterName("source");
		FluentActions.Invoking(() => Scripts.Parse("a").Apply(new TextChange(0, 0, tooLong))).Should().Throw<ArgumentException>().WithParameterName("change");
	}

	[Fact]
	public void Parse_ReadsATwoMegabyteScriptAndAppliesAChangeToIt()
	{
		var scene = "SAM\nHello there, how are you today?\n\nANA\nVery well, thank you.\n\nThey look at each other.\n\n";
		var source = "Title: Long\n\n" + string.Concat(Enumerable.Repeat(scene, (2 * 1024 * 1024 / scene.Length) + 1));

		var document = ScreenplayDocument.Parse(source, TestContext.Current.CancellationToken);
		var middle = document.Blocks[document.Blocks.Count / 2];
		var changed = document.Apply(new TextChange(middle.Range.Start, 0, "Lights fade.\n\n"));

		source.Length.Should().BeGreaterThan(2 * 1024 * 1024);
		document.Blocks.Count.Should().BeGreaterThan(60_000);
		changed.Blocks.Should().HaveCount(document.Blocks.Count + 1);
		Scripts.Shapes(changed).Should().Equal(Scripts.Shapes(Scripts.Parse(changed.Source)));
	}

	[Fact]
	public void Restore_GivesTheBlocksTheirKeptIds()
	{
		var restored = ScreenplayDocument.Restore("SAM\nHi.\n\nANA\nHello.", [new BlockId(7), new BlockId(3)], 9);

		restored.Blocks.Select(static block => block.Id.Value).Should().Equal(7, 3);
		restored.NextBlockId.Should().Be(9);
		restored.Find(new BlockId(3))!.CharacterKey.Should().Be("ANA");
		restored.Find(new BlockId(4)).Should().BeNull();
		new BlockId(7).ToString().Should().Be("7");
	}

	[Theory]
	[InlineData(new[] { 1 }, 5)]
	[InlineData(new[] { 1, 1 }, 5)]
	[InlineData(new[] { 1, 5 }, 5)]
	[InlineData(new[] { 0, 2 }, 5)]
	public void Restore_RefusesIdsThatDoNotFit(int[] ids, int next)
	{
		FluentActions.Invoking(() => ScreenplayDocument.Restore("SAM\nHi.\n\nANA\nHello.", [.. ids.Select(static id => new BlockId(id))], next))
			.Should().Throw<ArgumentException>().WithParameterName("blockIds");
	}
}
