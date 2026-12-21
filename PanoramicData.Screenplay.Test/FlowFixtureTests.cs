using System.Text.Json.Nodes;
using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

/// <summary>Runs the flow grammar's conformance fixtures, which the JavaScript module in PanoramicData.Blazor runs too.</summary>
public sealed class FlowFixtureTests
{
	public static TheoryData<string> Cases() => [.. FlowFixture.All().Select(static fixture => fixture.ToString())];

	[Theory]
	[MemberData(nameof(Cases))]
	public void Fixture_GivesTheExpectedTextAndState(string name)
	{
		var fixture = FlowFixture.All().Single(fixture => fixture.ToString() == name);
		var state = FlowGrammar.Begin(fixture.Text, fixture.Caret);
		string? added = null;
		foreach (var key in FlowKey.Parse(fixture.Keys))
		{
			var result = FlowGrammar.Press(state, key, fixture.Context);
			TextChange.Apply(state.Text, result.Changes).Should().Be(result.State.Text, "the changes must turn the text before a key into the text after it");
			added = result.AddedCharacter ?? added;
			state = result.State;
		}

		Check(fixture, state, added);
	}

	[Fact]
	public void Fixtures_AreThere()
	{
		FlowFixture.All().Should().HaveCountGreaterThan(100);
	}

	[Fact]
	public void Fixtures_HaveUniqueNames()
	{
		FlowFixture.All().Select(static fixture => fixture.ToString()).Should().OnlyHaveUniqueItems();
	}

	private static void Check(FlowFixture fixture, FlowState state, string? added)
	{
		var expect = fixture.Expect;
		FlowFixture.Marked(state.Text, state.Caret).Should().Be(expect["text"]!.GetValue<string>());
		if (expect["mode"] is { } mode)
		{
			state.Mode.ToString().Should().Be(mode.GetValue<string>());
		}

		if (expect["added"] is { } character)
		{
			added.Should().Be(character.GetValue<string>());
		}

		CheckSuggestion(expect, FlowGrammar.Suggest(state, fixture.Context));
	}

	private static void CheckSuggestion(JsonObject expect, FlowSuggestion suggestion)
	{
		if (expect["options"] is JsonArray options)
		{
			suggestion.Options.Should().Equal(options.Select(static option => option!.GetValue<string>()));
		}

		if (expect["selected"] is { } selected)
		{
			suggestion.Selected.Should().Be(selected.GetValue<int>());
		}

		if (expect["ghost"] is { } ghost)
		{
			suggestion.Ghost.Should().Be(ghost.GetValue<string>());
		}

		if (expect["prompt"] is { } prompt)
		{
			suggestion.Prompt.Should().Be(prompt.GetValue<string>());
		}

		if (expect["announcement"] is { } announcement)
		{
			suggestion.Announcement.Should().Be(announcement.GetValue<string>());
		}
	}
}
