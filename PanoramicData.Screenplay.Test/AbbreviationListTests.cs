using System.Text.Json;
using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class AbbreviationListTests
{
	[Fact]
	public void Defaults_HaveTheOwnersAbbreviations()
	{
		AbbreviationList.Defaults.Entries.Select(static entry => $"{entry.Abbreviation} {entry.Name}")
			.Should().Equal("e Enter", "en Enter", "x Exit", "ex Exit", "b Blackout", "l Lights", "s Sound", "p Pause", "c Crosses", "si Sits", "st Stands");
	}

	[Theory]
	[InlineData("e", "Enter")]
	[InlineData("en", "Enter")]
	[InlineData("x", "Exit")]
	[InlineData("EX", "Exit")]
	[InlineData("s", "Sound")]
	[InlineData("si", "Sits")]
	[InlineData("st", "Stands")]
	[InlineData("sit", "Sits")]
	[InlineData("sx", "Sound")]
	public void Find_TakesTheLongestMatch(string typed, string name)
	{
		AbbreviationList.Defaults.Find(typed)!.Name.Should().Be(name);
	}

	[Theory]
	[InlineData("")]
	[InlineData("q")]
	[InlineData("zz")]
	public void Find_NoMatch_IsNull(string typed)
	{
		AbbreviationList.Defaults.Find(typed).Should().BeNull();
	}

	[Fact]
	public void Get_FindsExactly()
	{
		AbbreviationList.Defaults.Get("SI")!.Name.Should().Be("Sits");
		AbbreviationList.Defaults.Get("sit").Should().BeNull();
	}

	[Fact]
	public void With_AddsAndReplaces()
	{
		var knock = new DirectionAbbreviation { Abbreviation = "k", Name = "Knock", Modern = new("Knocking at the door."), Classic = new("Knocking within.") };
		var black = new DirectionAbbreviation { Abbreviation = "B", Name = "Black", Modern = new("Black."), Classic = new("Black.") };

		var list = AbbreviationList.Defaults.With(knock).With(black);

		list.Entries.Should().HaveCount(AbbreviationList.Defaults.Entries.Count + 1);
		list.Find("k").Should().Be(knock);
		list.Find("b").Should().Be(black);
		AbbreviationList.Defaults.Find("b")!.Name.Should().Be("Blackout");
	}

	[Fact]
	public void Json_RoundTrips()
	{
		var json = AbbreviationList.Defaults.ToJson();

		var read = AbbreviationList.FromJson(json);

		read.Entries.Should().Equal(AbbreviationList.Defaults.Entries);
		json.Should().Contain("\"abbreviation\": \"x\"").And.Contain("\"whoFirst\": \"OffStage\"").And.Contain("\"everyone\": \"Exeunt.\"");
	}

	[Fact]
	public void FromJson_ReadsWhatTheFixturesWrite()
	{
		var list = AbbreviationList.FromJson("""[{ "abbreviation": "w", "name": "Waves", "modern": { "one": "{who} waves." }, "classic": { "one": "{who} waves." }, "asksWho": true }]""");

		list.Entries.Should().ContainSingle().Which.Should().Match<DirectionAbbreviation>(entry => entry.AsksWho && entry.WhoFirst == WhoOrder.RecentSpeaker);
	}

	[Fact]
	public void FromJson_NotAList_Throws()
	{
		FluentActions.Invoking(() => AbbreviationList.FromJson("null")).Should().Throw<JsonException>();
		FluentActions.Invoking(() => AbbreviationList.FromJson("{}")).Should().Throw<JsonException>();
	}

	[Theory]
	[InlineData("")]
	[InlineData("k1")]
	[InlineData("k k")]
	public void Constructor_RejectsAbbreviationsThatAreNotLetters(string abbreviation)
	{
		var entry = new DirectionAbbreviation { Abbreviation = abbreviation, Name = "Knock", Modern = new("Knock."), Classic = new("Knock.") };

		FluentActions.Invoking(() => new AbbreviationList([entry])).Should().Throw<ArgumentException>();
	}

	[Fact]
	public void Constructor_RejectsMissingWording()
	{
		var entry = new DirectionAbbreviation { Abbreviation = "k", Name = "Knock", Modern = new(string.Empty), Classic = new("Knock.") };

		FluentActions.Invoking(() => new AbbreviationList([entry])).Should().Throw<ArgumentException>();
		FluentActions.Invoking(() => new AbbreviationList(null!)).Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public void Wording_FallsBack()
	{
		var wording = new DirectionWording("{who} waves.");

		wording.For(1, false).Should().Be("{who} waves.");
		wording.For(2, false).Should().Be("{who} waves.");
		wording.For(0, true).Should().Be("{who} waves.");
		new DirectionWording("a", "b").For(0, true).Should().Be("b");
		new DirectionWording("a", "b", "c").For(3, true).Should().Be("c");
	}
}
