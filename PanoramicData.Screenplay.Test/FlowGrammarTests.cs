using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class FlowGrammarTests
{
	/// <summary>The transitions of the design's state diagram, each as the mode before, the key and the mode after.</summary>
	public static TheoryData<FlowMode, FlowKeyKind, FlowMode> DiagramTransitions() => new()
	{
		{ FlowMode.Text, FlowKeyKind.Enter, FlowMode.Text },
		{ FlowMode.Text, FlowKeyKind.Enter, FlowMode.Block },
		{ FlowMode.Block, FlowKeyKind.Character, FlowMode.Typed },
		{ FlowMode.Typed, FlowKeyKind.Character, FlowMode.Typed },
		{ FlowMode.Typed, FlowKeyKind.Character, FlowMode.Speech },
		{ FlowMode.Typed, FlowKeyKind.Tab, FlowMode.Who },
		{ FlowMode.Typed, FlowKeyKind.Tab, FlowMode.Text },
		{ FlowMode.Block, FlowKeyKind.Tab, FlowMode.Direction },
		{ FlowMode.Block, FlowKeyKind.Character, FlowMode.Speech },
		{ FlowMode.Who, FlowKeyKind.Enter, FlowMode.Text },
		{ FlowMode.Direction, FlowKeyKind.Character, FlowMode.Text },
		{ FlowMode.Block, FlowKeyKind.Enter, FlowMode.Structure },
		{ FlowMode.Structure, FlowKeyKind.Enter, FlowMode.Structure },
		{ FlowMode.Structure, FlowKeyKind.Character, FlowMode.Text },
		{ FlowMode.Speech, FlowKeyKind.Character, FlowMode.Text },
		{ FlowMode.Typed, FlowKeyKind.Backspace, FlowMode.Block },
		{ FlowMode.Structure, FlowKeyKind.Escape, FlowMode.Block }
	};

	[Theory]
	[MemberData(nameof(DiagramTransitions))]
	public void Fixtures_CoverEveryTransitionOfTheStateDiagram(FlowMode from, FlowKeyKind key, FlowMode to)
	{
		Transitions().Should().Contain((from, key, to));
	}

	[Fact]
	public void Begin_ChecksTheCaret()
	{
		FluentActions.Invoking(() => FlowGrammar.Begin("abc", 4)).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => FlowGrammar.Begin("abc", -1)).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => FlowGrammar.Begin(null!, 0)).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void Press_ChecksItsArguments()
	{
		var state = FlowGrammar.Begin(string.Empty, 0);

		FluentActions.Invoking(() => FlowGrammar.Press(null!, FlowKey.Enter, new FlowContext())).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => FlowGrammar.Press(state, FlowKey.Enter, null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => FlowGrammar.Press(state, (IEnumerable<FlowKey>)null!, new FlowContext())).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => FlowGrammar.Suggest(null!, new FlowContext())).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void Press_ManyKeys_WritesASpeech()
	{
		var context = new FlowContext { Cast = [new FlowCastMember("Cinderella")] };

		var state = FlowGrammar.Press(FlowGrammar.Begin(".SCENE 1\n\n", 10), FlowKey.Parse("c Hello."), context);

		state.Text.Should().Be(".SCENE 1\n\nCINDERELLA\nHello.");
	}

	[Fact]
	public void Press_TypingInText_IsNotHandled()
	{
		var result = FlowGrammar.Press(FlowGrammar.Begin("abc", 3), FlowKey.Type('d'), new FlowContext());

		result.Handled.Should().BeFalse();
		result.Changes.Should().Equal(new TextChange(3, 0, "d"));
	}

	[Fact]
	public void Press_AcceptingASpeaker_IsHandled()
	{
		var context = new FlowContext { Cast = [new FlowCastMember("ANA")] };
		var typed = FlowGrammar.Press(FlowGrammar.Begin(string.Empty, 0), FlowKey.Type('a'), context);

		var result = FlowGrammar.Press(typed.State, FlowKey.Type(' '), context);

		typed.Handled.Should().BeFalse();
		result.Handled.Should().BeTrue();
		result.Changes.Should().Equal(new TextChange(0, 1, "ANA\n"));
	}

	[Fact]
	public void Suggest_GivesNothingInAnEmptySpeechButAPrompt()
	{
		var state = new FlowState { Mode = FlowMode.Speech };

		FlowGrammar.Suggest(state, new FlowContext()).Should().Be(new FlowSuggestion { Prompt = "Backspace: choose again." });
	}

	[Fact]
	public void Who_WithAnAbbreviationNoLongerInTheList_GoesBackToWriting()
	{
		var state = new FlowState { Mode = FlowMode.Who, Abbreviation = "q" };

		FlowGrammar.Press(state, FlowKey.Enter, new FlowContext()).State.Mode.Should().Be(FlowMode.Text);
		FlowGrammar.Suggest(state, new FlowContext()).Options.Should().BeEmpty();
	}

	[Fact]
	public void Structure_WithNothingThatFits_GoesBackToTheBlock()
	{
		var state = new FlowState { Text = ">THE END<\n\n", Caret = 11, Mode = FlowMode.Structure };

		FlowGrammar.Press(state, FlowKey.Enter, new FlowContext()).State.Mode.Should().Be(FlowMode.Block);
		FlowGrammar.Suggest(state, new FlowContext()).Options.Should().BeEmpty();
	}

	[Fact]
	public void StructureMenu_NumbersActsPastTwentyInFigures()
	{
		var acts = string.Concat(Enumerable.Range(1, 20).Select(static act => $">ACT {act}<\n\n.SCENE 1\n\nANA\nHi.\n\n"));

		var items = StructureMenu.Items(acts + ">END OF ACT 20<\n\n", acts.Length + 18);

		items.Select(static item => item.Text).Should().Contain(">ACT 21<");
		FluentActions.Invoking(() => StructureMenu.Items(null!, 0)).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void Parse_ReadsNamedKeys()
	{
		FlowKey.Parse("a{Enter}{Tab}{Backspace}{Escape}{Undo}{Paste:x y}{Choose:2}{Nope}").Should().Equal(
			FlowKey.Type('a'), FlowKey.Enter, FlowKey.Tab, FlowKey.Backspace, FlowKey.Escape, FlowKey.Undo, FlowKey.Paste("x y"), FlowKey.Choose(2),
			FlowKey.Type('{'), FlowKey.Type('N'), FlowKey.Type('o'), FlowKey.Type('p'), FlowKey.Type('e'), FlowKey.Type('}'));
		FluentActions.Invoking(() => FlowKey.Parse(null!)).Should().Throw<ArgumentNullException>();
	}

	[Theory]
	[InlineData("", 0, true)]
	[InlineData("\n", 1, true)]
	[InlineData("a\n\n", 3, true)]
	[InlineData("a\n", 2, false)]
	[InlineData("a\n\nb", 3, false)]
	[InlineData("a\n\n\nb", 3, true)]
	public void IsBlockPosition_IsAnEmptyLineAfterABlankOne(string text, int caret, bool expected)
	{
		FlowGrammar.IsBlockPosition(text, caret).Should().Be(expected);
	}

	private static HashSet<(FlowMode, FlowKeyKind, FlowMode)> Transitions()
	{
		var transitions = new HashSet<(FlowMode, FlowKeyKind, FlowMode)>();
		foreach (var fixture in FlowFixture.All())
		{
			var state = FlowGrammar.Begin(fixture.Text, fixture.Caret);
			foreach (var key in FlowKey.Parse(fixture.Keys))
			{
				var next = FlowGrammar.Press(state, key, fixture.Context).State;
				transitions.Add((state.Mode, key.Kind, next.Mode));
				state = next;
			}
		}

		return transitions;
	}
}
