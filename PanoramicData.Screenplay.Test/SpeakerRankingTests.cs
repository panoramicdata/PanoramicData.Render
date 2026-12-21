using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

public sealed class SpeakerRankingTests
{
	private static readonly SpeakerCandidate _cinderella = new("CINDERELLA", "CINDERELLA", "CINDERS", 40);
	private static readonly SpeakerCandidate _charming = new("CHARMING", "CHARMING", null, 90);
	private static readonly SpeakerCandidate _clock = new("CLOCK", "CLOCK", null, 3);
	private static readonly SpeakerCandidate _buttons = new("BUTTONS", "BUTTONS", null, 120);
	private static readonly SpeakerCandidate _baron = new("BARON", "BARON", "HARDUP", 20);
	private static readonly SpeakerCandidate _dandini = new("DANDINI", "DANDINI", null, 20);

	private static SpeakerContext Scene(string[] onStage, string[] cast, string? previous, string? recent) => new()
	{
		Characters = [_cinderella, _charming, _clock, _buttons, _baron, _dandini],
		OnStage = onStage.ToHashSet(),
		SceneCast = cast.ToHashSet(),
		PreviousSpeaker = previous,
		RecentSpeaker = recent
	};

	[Fact]
	public void C_GivesTheMostRecentCOnStage_ThenTheNextMostFrequent()
	{
		var context = Scene(["CINDERELLA", "BUTTONS"], ["CINDERELLA", "BUTTONS"], "BUTTONS", "CINDERELLA");

		SpeakerRanking.Rank(context, "c").Select(static candidate => candidate.Name).Should().Equal("CINDERELLA", "CHARMING", "CLOCK");
	}

	[Fact]
	public void C_GivesTheCOnStage_EvenWhenAnotherSpeaksMore()
	{
		var context = Scene(["CLOCK", "BUTTONS"], ["CLOCK", "BUTTONS"], "BUTTONS", null);

		SpeakerRanking.Rank(context, "C").Select(static candidate => candidate.Name).Should().Equal("CLOCK", "CHARMING", "CINDERELLA");
	}

	[Fact]
	public void Rank_OrdersTheTiers()
	{
		// Recent on stage, then others on stage, then the scene's cast off stage, then everyone else; the previous speaker last.
		var context = Scene(["CLOCK", "DANDINI", "BUTTONS"], ["CLOCK", "DANDINI", "BUTTONS", "BARON"], "BUTTONS", "CLOCK");

		SpeakerRanking.Rank(context, string.Empty).Select(static candidate => candidate.Name)
			.Should().Equal("CLOCK", "DANDINI", "BARON", "CHARMING", "CINDERELLA", "BUTTONS");
	}

	[Fact]
	public void Rank_RecentSpeakerOffStage_FallsToTheScenesCast()
	{
		var context = Scene(["BUTTONS"], ["BUTTONS", "CLOCK"], "BUTTONS", "CLOCK");

		SpeakerRanking.Rank(context, "c").Select(static candidate => candidate.Name).Should().Equal("CLOCK", "CHARMING", "CINDERELLA");
	}

	[Fact]
	public void Rank_EqualCounts_OrdersByName()
	{
		var context = Scene([], [], null, null);

		SpeakerRanking.Rank(context, string.Empty).Select(static candidate => candidate.Name)
			.Should().Equal("BUTTONS", "CHARMING", "CINDERELLA", "BARON", "DANDINI", "CLOCK");
	}

	[Fact]
	public void Rank_MatchesShortNames()
	{
		SpeakerRanking.Rank(Scene([], [], null, null), "hard").Should().Equal(_baron);
		SpeakerRanking.Rank(Scene([], [], null, null), "CINDERS").Should().Equal(_cinderella);
	}

	[Fact]
	public void Rank_NoMatch_IsEmpty()
	{
		SpeakerRanking.Rank(Scene([], [], null, null), "z").Should().BeEmpty();
		SpeakerRanking.Rank(new SpeakerContext(), string.Empty).Should().BeEmpty();
	}

	[Fact]
	public void RankRecentSpeaker_PutsTheLastSpeakerFirst()
	{
		var context = Scene(["CINDERELLA", "BUTTONS", "CLOCK"], ["CINDERELLA", "BUTTONS", "CLOCK", "BARON"], "BUTTONS", "CINDERELLA");

		SpeakerRanking.Rank(context, string.Empty, WhoOrder.RecentSpeaker).Select(static candidate => candidate.Name)
			.Should().Equal("BUTTONS", "CINDERELLA", "CLOCK", "BARON", "CHARMING", "DANDINI");
	}

	[Fact]
	public void RankRecentSpeaker_LastSpeakerOffStage_IsNotFirst()
	{
		var context = Scene(["CINDERELLA"], ["CINDERELLA", "BUTTONS"], "BUTTONS", "CINDERELLA");

		SpeakerRanking.Rank(context, string.Empty, WhoOrder.RecentSpeaker).Select(static candidate => candidate.Name)
			.Should().Equal("CINDERELLA", "BUTTONS", "CHARMING", "BARON", "DANDINI", "CLOCK");
	}

	[Fact]
	public void RankOffStage_PutsTheScenesCastOffStageFirst()
	{
		var context = Scene(["BUTTONS", "CLOCK"], ["BUTTONS", "CLOCK", "DANDINI"], "BUTTONS", "CLOCK");

		SpeakerRanking.Rank(context, string.Empty, WhoOrder.OffStage).Select(static candidate => candidate.Name)
			.Should().Equal("DANDINI", "CHARMING", "CINDERELLA", "BARON", "BUTTONS", "CLOCK");
	}

	[Fact]
	public void Rank_RejectsNulls()
	{
		FluentActions.Invoking(() => SpeakerRanking.Rank(null!, string.Empty)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => SpeakerRanking.Rank(new SpeakerContext(), null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => _clock.Matches(null!)).Should().Throw<ArgumentNullException>();
	}
}
