using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Xunit;

namespace PanoramicData.Screenplay.Test;

/// <summary>
/// The parser's conformance fixtures: each <c>.fountain</c> source beside the <c>.json</c> blocks expected from it, with
/// line endings made line feeds. Another implementation of the reading can run the same fixtures.
/// </summary>
public sealed class ConformanceFixtureTests
{
	public static TheoryData<string> Fixtures() =>
	[
		.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures"), "*.fountain", SearchOption.AllDirectories)
			.Select(static path => Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "Fixtures"), path))
			.Order(StringComparer.Ordinal)
	];

	[Theory]
	[MemberData(nameof(Fixtures))]
	public void Fixture_ReadsAsExpected(string fixture)
	{
		var document = Scripts.Parse(Scripts.Fixture(fixture));
		var expected = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Parser", Path.GetFileNameWithoutExtension(fixture) + ".json");

		Describe(document).Should().Be(File.ReadAllText(expected).ReplaceLineEndings("\n").TrimEnd());
	}

	public static string Describe(ScreenplayDocument document)
	{
		var title = new JsonArray([.. document.TitlePage.Select(static field => new JsonObject { ["key"] = field.Key, ["value"] = field.Value })]);
		var blocks = new JsonArray([.. document.Blocks.Select(Describe)]);
		return new JsonObject { ["titlePage"] = title, ["blocks"] = blocks }
			.ToJsonString(new JsonSerializerOptions { WriteIndented = true, IndentCharacter = '\t', IndentSize = 1 })
			.ReplaceLineEndings("\n");
	}

	private static JsonObject Describe(ScreenplayBlock block)
	{
		var node = new JsonObject
		{
			["kind"] = block.Kind.ToString(),
			["form"] = block.Form.ToString(),
			["start"] = block.Range.Start,
			["length"] = block.Range.Length,
			["text"] = block.Text
		};
		AddSpeech(block, node);
		if (block.CharacterKeys.Count > 0)
		{
			node["characterKeys"] = new JsonArray([.. block.CharacterKeys.Select(static key => JsonValue.Create(key))]);
		}

		if (block.SectionDepth > 0)
		{
			node["sectionDepth"] = block.SectionDepth;
		}

		return node;
	}

	private static void AddSpeech(ScreenplayBlock block, JsonObject node)
	{
		if (block.CharacterKey is null)
		{
			return;
		}

		node["character"] = block.Character;
		node["characterKey"] = block.CharacterKey;
		node["extension"] = block.Extension;
		node["dual"] = block.IsDualDialogue;
		node["lines"] = new JsonArray([.. block.Lines.Select(static line => new JsonObject { ["text"] = line.Text, ["parenthetical"] = line.IsParenthetical })]);
	}
}
