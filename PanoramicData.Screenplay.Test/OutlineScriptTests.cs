using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

/// <summary>
/// The outline reading of Fountain for the stage: a section (#) is an act and a deeper section (##) or a scene heading a
/// scene; a cue in capitals above dialogue starts a speech, with its parentheticals; action and transitions are stage
/// directions; a synopsis is a beat; a page break turns the page; notes and the boneyard are left out; the title page
/// gives the title.
/// </summary>
public sealed class OutlineScriptTests
{
	[Fact]
	public void Outline_ReadsActsScenesSpeechesDirectionsBeatsAndPages()
	{
		var document = Scripts.Parse(Scripts.Outline);

		document.TitlePage.Single(static field => field.Key == "Title").Value.Should().Be("The Test");
		Structure(document).Should().Equal(
			("Act One", "The kitchen"),
			("Act One", "INT. KITCHEN - NIGHT"),
			("Act Two", "THE GARDEN"));
		var kitchen = Items(document, "INT. KITCHEN - NIGHT");
		kitchen.Select(static item => (item.Kind, item.Character, item.Text, item.Parenthetical, item.Page)).Should().Equal(
			(ScreenplayBlockKind.Direction, (string?)null, "A small kitchen. MOTHER stirs a pot.", (string?)null, 1),
			(ScreenplayBlockKind.Speech, "MOTHER", "Is that you?", "quietly", 1),
			(ScreenplayBlockKind.Speech, "MOTHER", "Is that you, Jack?", "louder", 1),
			(ScreenplayBlockKind.Speech, "JACK", "It is.", null, 1),
			(ScreenplayBlockKind.Direction, null, "CUT TO:", null, 1),
			(ScreenplayBlockKind.Note, null, "Jack and Mother argue about the cow.", null, 2),
			(ScreenplayBlockKind.Speech, "McCLANE", "Yippee.", null, 2));
		Items(document, "THE GARDEN").Should().ContainSingle().Which.Should().Be((ScreenplayBlockKind.EndOf, (string?)null, "THE END", (string?)null, 2));
		document.Characters.Select(static character => character.Name).Should().Equal("MOTHER", "JACK", "McCLANE");
	}

	[Fact]
	public void Outline_StartsScenesWithNoActAndActsWithNoScene()
	{
		var document = Scripts.Parse("## The village\n\nJACK\nHello.\n\n# Act 3\n\n## The castle\n\nGIANT\nFee fi fo fum.\n");

		Structure(document).Should().Equal(((string?)null, "The village"), ("Act 3", "The castle"));
		document.Characters.Select(static character => character.Key).Should().Equal("JACK", "GIANT");
	}

	[Theory]
	[InlineData("EXT. CASTLE - NIGHT\n\nHAMLET\nTo be.")]
	[InlineData("\nHAMLET\nTo be.\n\nOPHELIA\nMy lord.\n")]
	public void Outline_ReadsNamesAboveLinesAsSpeeches(string source)
	{
		Scripts.Parse(source).Blocks.Should().Contain(static block => block.Kind == ScreenplayBlockKind.Speech && block.CharacterKey == "HAMLET");
	}

	private static List<(string? Act, string Scene)> Structure(ScreenplayDocument document)
	{
		var scenes = new List<(string? Act, string Scene)>();
		string? act = null;
		foreach (var block in document.Blocks)
		{
			if (block.Kind == ScreenplayBlockKind.Act)
			{
				act = block.Text;
			}
			else if (block.Kind == ScreenplayBlockKind.Scene)
			{
				scenes.Add((act, block.Text));
			}
		}

		return scenes;
	}

	// A scene's items as the stage reader gives them: one per spoken line, with its parenthetical and its page.
	private static List<(ScreenplayBlockKind Kind, string? Character, string Text, string? Parenthetical, int Page)> Items(ScreenplayDocument document, string scene)
	{
		var items = new List<(ScreenplayBlockKind, string?, string, string?, int)>();
		var page = 1;
		var inScene = false;
		foreach (var block in document.Blocks)
		{
			page += block.Kind == ScreenplayBlockKind.PageBreak ? 1 : 0;
			inScene = block.Kind == ScreenplayBlockKind.Scene ? block.Text == scene : inScene;
			if (inScene && block.Kind is not (ScreenplayBlockKind.Scene or ScreenplayBlockKind.Act or ScreenplayBlockKind.PageBreak))
			{
				items.AddRange(Expand(block, page));
			}
		}

		return items;
	}

	private static IEnumerable<(ScreenplayBlockKind, string?, string, string?, int)> Expand(ScreenplayBlock block, int page)
	{
		if (block.Kind != ScreenplayBlockKind.Speech)
		{
			yield return (block.Kind, null, string.Join(' ', block.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)), null, page);
			yield break;
		}

		string? parenthetical = null;
		foreach (var line in block.Lines)
		{
			if (line.IsParenthetical)
			{
				parenthetical = line.Text[1..^1];
				continue;
			}

			yield return (block.Kind, block.Character, line.Text, parenthetical, page);
			parenthetical = null;
		}
	}
}
