using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class TextChangeTests
{
	[Fact]
	public void Apply_ReplacesTheRangeWithTheText()
	{
		new TextChange(4, 5, "Mary").Apply("Get Annie in.").Should().Be("Get Mary in.");
		new TextChange(0, 0, "Oh. ").Apply("Hello.").Should().Be("Oh. Hello.");
		new TextChange(5, 1, string.Empty).Apply("Hello.").Should().Be("Hello");
		new TextChange(2, 3, "x").Range.Should().Be(new TextRange(2, 3));
	}

	[Fact]
	public void Invert_GivesTheChangeThatUndoesIt()
	{
		const string source = "Get Annie in.";
		var change = new TextChange(4, 5, "Mary");

		var inverse = change.Invert(source);

		inverse.Should().Be(new TextChange(4, 4, "Annie"));
		inverse.Apply(change.Apply(source)).Should().Be(source);
	}

	[Fact]
	public void Changes_ApplyInOrderAndInvertInReverse()
	{
		const string source = "ANA\nHello.";
		TextChange[] changes = [new(0, 3, "SAM"), new(4, 0, "Oh. "), new(8, 6, "Goodbye.")];

		var changed = TextChange.Apply(source, changes);
		var inverse = TextChange.Invert(source, changes);

		changed.Should().Be("SAM\nOh. Goodbye.");
		inverse.Should().HaveCount(3);
		inverse[0].Should().Be(new TextChange(8, 8, "Hello."));
		TextChange.Apply(changed, inverse).Should().Be(source);
	}

	[Fact]
	public void Changes_ApplyThenInvertGivesTheOriginal_ForRandomChanges()
	{
		var random = new TestRandom(421);
		foreach (var source in Scripts.FixtureSources())
		{
			for (var trial = 0; trial < 50; trial++)
			{
				var changes = RandomEdits.Changes(random, source, random.Next(1, 6));

				var changed = TextChange.Apply(source, changes);

				TextChange.Apply(changed, TextChange.Invert(source, changes)).Should().Be(source);
			}
		}
	}

	[Fact]
	public void Changes_CheckTheirArguments()
	{
		FluentActions.Invoking(static () => new TextChange(-1, 0, "a")).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(static () => new TextChange(0, -1, "a")).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(static () => new TextChange(0, 0, null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(static () => new TextChange(3, 2, "a").Apply("abcd")).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(static () => new TextChange(3, 2, "a").Invert("abcd")).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(static () => new TextChange(0, 0, "a").Apply(null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(static () => TextChange.Apply("a", null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(static () => TextChange.Invert("a", null!)).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void TextRange_KnowsItsEnd()
	{
		var range = new TextRange(3, 4);

		range.End.Should().Be(7);
	}
}
