using System.Text.Json;
using System.Text.Json.Nodes;

namespace PanoramicData.Screenplay.Test;

/// <summary>
/// One case of the flow grammar's conformance fixtures, read from the JSON files the package ships in
/// <c>fixtures/flow</c>. A case gives the text, with <c>|</c> marking the caret (the end when there is none), the keys,
/// and what is expected after them. The file's <c>defaults</c> fill in what a case leaves out.
/// </summary>
internal sealed record FlowFixture(string File, string Name, FlowContext Context, string Text, int Caret, string Keys, JsonObject Expect)
{
	public static string Folder => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Flow");

	public static IEnumerable<FlowFixture> All() =>
		Directory.GetFiles(Folder, "*.json").Order(StringComparer.Ordinal).SelectMany(Read);

	public static (string Text, int Caret) WithCaret(string marked)
	{
		var caret = marked.IndexOf('|', StringComparison.Ordinal);
		return caret < 0 ? (marked, marked.Length) : (marked.Remove(caret, 1), caret);
	}

	public static string Marked(string text, int caret) => text.Insert(caret, "|");

	private static IEnumerable<FlowFixture> Read(string path)
	{
		var root = JsonNode.Parse(System.IO.File.ReadAllText(path))!.AsObject();
		var defaults = root["defaults"]?.AsObject() ?? [];
		foreach (var node in root["cases"]!.AsArray())
		{
			var item = node!.AsObject();
			var (text, caret) = WithCaret(Value(item, defaults, "text") ?? string.Empty);
			yield return new FlowFixture(
				Path.GetFileName(path),
				item["name"]!.GetValue<string>(),
				ReadContext(item, defaults),
				text,
				caret,
				item["keys"]!.GetValue<string>(),
				item["expect"]!.AsObject());
		}
	}

	private static string? Value(JsonObject item, JsonObject defaults, string name) =>
		(item[name] ?? defaults[name])?.GetValue<string>();

	private static FlowContext ReadContext(JsonObject item, JsonObject defaults)
	{
		var cast = (item["cast"] ?? defaults["cast"])?.AsArray()
			.Select(static member => new FlowCastMember(member!["name"]!.GetValue<string>(), member["shortName"]?.GetValue<string>()))
			.ToList() ?? [];
		var abbreviations = AbbreviationList.Defaults;
		var added = item["addAbbreviations"] ?? defaults["addAbbreviations"];
		if (added is not null)
		{
			abbreviations = AbbreviationList.FromJson(added.ToJsonString()).Entries.Aggregate(abbreviations, static (list, entry) => list.With(entry));
		}

		var convention = Value(item, defaults, "convention") is "Classic" ? DirectionConvention.Classic : DirectionConvention.Modern;
		return new FlowContext { Cast = cast, Abbreviations = abbreviations, Convention = convention };
	}

	public override string ToString() => $"{File}: {Name}";
}
