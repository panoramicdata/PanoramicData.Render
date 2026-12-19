using System.Text;

namespace PanoramicData.Screenplay;

/// <summary>
/// Writes a script as Fountain in the dialect PanoramicData.Render prints: acts as centred <c>&gt;ACT ONE&lt;</c> text and
/// scenes as forced <c>.SCENE 1</c> headings or <c>INT.</c> and <c>EXT.</c> headings. Every block is marked so that it
/// reads back as the same kind with the same text. Blocks are separated by a blank line, and lines end with line feeds.
/// </summary>
public static class FountainWriter
{
	/// <summary>Writes a document.</summary>
	/// <param name="document">The document.</param>
	/// <returns>The Fountain source.</returns>
	public static string Write(ScreenplayDocument document)
	{
		ArgumentNullException.ThrowIfNull(document);
		var parts = new List<string>(document.Blocks.Count + 1);
		if (document.TitlePage.Count > 0)
		{
			parts.Add(string.Join('\n', document.TitlePage.Select(TitleField)));
		}

		foreach (var block in document.Blocks)
		{
			var written = WriteBlock(block);
			parts.Add(parts.Count == 0 ? GuardFirst(block, written) : written);
		}

		return new StringBuilder().AppendJoin("\n\n", parts).Append('\n').ToString();
	}

	private static string TitleField(TitlePageField field)
	{
		var lines = field.Value.Split('\n');
		var head = lines[0].Length == 0 ? $"{field.Key}:" : $"{field.Key}: {lines[0]}";
		return string.Join("\n   ", lines.Skip(1).Prepend(head));
	}

	// With no title page, a first line such as "HAMLET: To be." would read as one.
	private static string GuardFirst(ScreenplayBlock block, string written)
	{
		if (!FountainSyntax.TitleField(written.Split('\n')[0]).Success || FountainSyntax.IsTransition(written.Split('\n')[0].Trim()))
		{
			return written;
		}

		return block.Form switch
		{
			FountainForm.Dialogue => '@' + written,
			FountainForm.Heading => '.' + written,
			_ => '!' + written
		};
	}

	private static string WriteBlock(ScreenplayBlock block) => block.Form switch
	{
		FountainForm.PageBreak => "===",
		FountainForm.Synopsis => $"= {block.Text}",
		FountainForm.Note => $"[[{block.Text}]]",
		FountainForm.Centered => $">{block.Text}<",
		FountainForm.Lyric => string.Join('\n', block.Text.Split('\n').Select(static line => '~' + line)),
		FountainForm.Dialogue => Speech(block),
		FountainForm.Transition => Transition(block.Text),
		FountainForm.Action => Action(block.Text),
		_ => Heading(block)
	};

	private static string Heading(ScreenplayBlock block)
	{
		if (block.Kind == ScreenplayBlockKind.Act)
		{
			return BlockClassifier.IsAct(block.Text) ? $">{block.Text}<" : $"# {block.Text}";
		}

		var forced = block.Form == FountainForm.Section || !FountainSyntax.IsSceneHeading(block.Text);
		return !forced ? block.Text : block.Text.StartsWith('.') || block.Text.Length == 0 ? $"## {block.Text}" : $".{block.Text}";
	}

	private static string Transition(string text) =>
		FountainSyntax.IsTransition(text) && !text.StartsWith('>') ? text : $">{text}";

	private static string Speech(ScreenplayBlock block)
	{
		var cue = block.Cue!;
		var upper = FountainSyntax.IsUpperCue(cue) && !FountainSyntax.IsSceneHeading(cue) && !FountainSyntax.IsTransition(cue) && !cue.EndsWith('^');
		var line = (upper ? cue : '@' + cue) + (block.IsDualDialogue ? " ^" : string.Empty);
		return string.Join('\n', block.Lines.Select(static speech => speech.Text.Length == 0 ? "  " : speech.Text).Prepend(line));
	}

	// An action paragraph that would read as something else is forced with "!".
	private static string Action(string text)
	{
		var source = SourceText.Read(text);
		var read = new BlockReader(source, CancellationToken.None).Read(0, source.Lines.Count);
		return read is [{ Form: FountainForm.Action } only] && only.Text == text ? text : '!' + text;
	}
}
