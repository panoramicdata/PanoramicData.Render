using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PanoramicData.Render.Test;

/// <summary>Fountain sources whose parsed form is pinned, so the parser can change underneath the renderer without changing a PDF.</summary>
internal static class FountainCorpus
{
	public static readonly string Edge = string.Concat(
		"\uFEFFTitle: Edge Cases\r\nAuthor: Jules Poster\r\nContact:\r\n    hello@example.com\r\n\tsecond line\r\n\r\n",
		"# Act One\r\n## The kitchen\r\n= A synopsis line\r\n\r\n>CHARACTERS<\r\n\r\nANA - The caretaker.\r\n\r\n>ACT ONE<\r\n\r\n",
		".SCENE 1 #1#\r\n\r\n   Indented action keeps its indent.\nSecond line of action.\r\n!FORCED ACTION\r\n\r\n",
		"INT. KITCHEN - NIGHT\r\n\r\nA small kitchen. [[A note to leave out.]] MOTHER stirs a pot.\r\n\r\n",
		"MOTHER (V.O.)\r\n(quietly)\r\nIs that you?\r\n  \r\nStill me.\r\n\r\nJACK ^\r\nIt is.\r\n\r\n",
		"/* An old line\r\nin the boneyard */\r\nCUT TO:\r\n\r\n> FADE TO BLACK\r\n\r\n~First lyric\r\n~Second lyric\r\nNot a lyric.\r\n\r\n",
		"===\r\n\r\n@McCLANE\r\nYippee.\r\n\r\nEnter CINDERELLA and BUTTONS.\r\n\r\nCINDERELLA exits.\r\n\r\n>INTERVAL<\r\n\r\n",
		"lower case cue\r\nnot dialogue\r\n\r\n..not a heading\r\n\r\nFADE OUT.\r\n\r\n>END OF ACT ONE<\r\n\r\n>THE END<\r\n",
		"/* unclosed boneyard\r\nruns to the end");

	public const string Awkward = "HAMLET: To be.\n\nOPHELIA\nMy lord.\r\rNow a lone CR line.\r\rFADE IN:\n";

	public const string Untitled = "CUT TO:\n\nEXT. HILL - DAY\n\nSAM\n(beat)\nHello.\nAgain.\n\n>SMASH TO:\n\nANA ^\nNot today.\n\n#Section\n\nAction line\n#not a section boundary in a paragraph?\n";

	public static IEnumerable<(string Name, string Source)> All()
	{
		foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "TestData", "Examples"), "*.fountain").Order(StringComparer.Ordinal))
		{
			yield return (Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
		}

		yield return ("edge", Edge);
		yield return ("awkward", Awkward);
		yield return ("untitled", Untitled);
	}

	public static string Snapshot(FountainScript script)
	{
		var title = new JsonObject();
		foreach (var (key, value) in script.TitlePage.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
		{
			title[key] = value;
		}

		var blocks = new JsonArray();
		foreach (var block in script.Blocks)
		{
			blocks.Add(Snapshot(block));
		}

		var root = new JsonObject { ["titlePage"] = title, ["blocks"] = blocks };
		return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true, IndentCharacter = '\t', IndentSize = 1 }).ReplaceLineEndings("\n");
	}

	private static JsonObject Snapshot(FountainBlock block)
	{
		var node = new JsonObject { ["kind"] = block.Kind.ToString(), ["text"] = block.Text };
		if (block.Speech is { } speech)
		{
			var lines = new JsonArray();
			foreach (var line in speech)
			{
				lines.Add(new JsonObject { ["text"] = line.Text, ["parenthetical"] = line.Parenthetical });
			}

			node["speech"] = lines;
		}

		if (block.DualDialogue)
		{
			node["dual"] = true;
		}

		return node;
	}

	public static string ReadSnapshot(string name) =>
		File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "FountainSnapshots", name + ".json"), Encoding.UTF8).ReplaceLineEndings("\n");
}
