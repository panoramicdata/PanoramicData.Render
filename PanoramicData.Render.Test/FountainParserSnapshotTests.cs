using Xunit;

namespace PanoramicData.Render.Test;

/// <summary>
/// The renderer reads Fountain through PanoramicData.Screenplay. The parsed form of each example and edge case is pinned
/// to what the renderer's own parser produced before the move, so the page builder, and so every PDF, sees the same input.
/// </summary>
public sealed class FountainParserSnapshotTests
{
	public static TheoryData<string> Sources() => [.. FountainCorpus.All().Select(static source => source.Name)];

	[Theory]
	[MemberData(nameof(Sources))]
	public void Parse_MatchesThePinnedForm(string name)
	{
		var source = FountainCorpus.All().Single(item => item.Name == name).Source;

		var script = FountainScriptParser.Parse(source, TestContext.Current.CancellationToken);

		Assert.Equal(FountainCorpus.ReadSnapshot(name), FountainCorpus.Snapshot(script));
	}

	[Fact]
	public void Parse_LeavesOutlineSectionsSynopsesAndNotesUnprinted()
	{
		const string source = "# Act One\n\n## The kitchen\n\n= Jack argues.\n\n[[A note]]\n\nA kitchen.\n\n~One\n~Two";

		var script = FountainScriptParser.Parse(source, TestContext.Current.CancellationToken);

		Assert.Equal([FountainBlockKind.Action, FountainBlockKind.Lyric, FountainBlockKind.Lyric], script.Blocks.Select(static block => block.Kind));
		Assert.Equal(["A kitchen.", "One", "Two"], script.Blocks.Select(static block => block.Text));
	}
}
