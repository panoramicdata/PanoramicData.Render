namespace PanoramicData.Screenplay;

internal sealed partial class BlockReader
{
	// A cue in capitals, or forced with @, at the start of a block and followed directly by dialogue.
	private bool ReadDialogue(ref int index, List<ScreenplayBlock> blocks)
	{
		var cue = _lines[index].Text.Trim();
		if (cue.StartsWith('!') || index + 1 >= _lines.Count || FountainSyntax.IsBoundary(_lines[index + 1].Text))
		{
			return false;
		}

		var dual = cue.EndsWith('^');
		if (dual)
		{
			cue = cue[..^1].TrimEnd();
		}

		cue = ReadCue(index, cue);
		if (cue.Length == 0)
		{
			return false;
		}

		var first = index;
		var lines = ReadSpeech(ref index);
		blocks.Add(Speech(first, index - 1, cue, dual, lines));
		return true;
	}

	private string ReadCue(int index, string cue)
	{
		if (cue.StartsWith('@'))
		{
			return cue[1..].Trim();
		}

		return StartsBlock(index) && FountainSyntax.IsUpperCue(cue) && !FountainSyntax.IsSceneHeading(cue)
			&& !FountainSyntax.IsTransition(cue) && !cue.StartsWith('>')
			? cue
			: string.Empty;
	}

	private List<SpeechLine> ReadSpeech(ref int index)
	{
		var speech = new List<SpeechLine>();
		index++;
		while (index < _lines.Count && !FountainSyntax.IsBoundary(_lines[index].Text))
		{
			var line = _lines[index++].Text.Trim();
			speech.Add(new SpeechLine(line, line.StartsWith('(') && line.EndsWith(')')));
		}

		return speech;
	}

	private ScreenplayBlock Speech(int first, int last, string cue, bool dual, List<SpeechLine> lines)
	{
		var bracket = cue.IndexOf('(');
		var name = (bracket > 0 ? cue[..bracket] : cue).Trim();
		return Block(ScreenplayBlockKind.Speech, FountainForm.Dialogue, first, last, cue) with
		{
			Cue = cue,
			Character = name,
			CharacterKey = CharacterKeys.Of(name),
			Extension = bracket > 0 ? cue[bracket..].Trim() : null,
			IsDualDialogue = dual,
			Lines = lines
		};
	}
}
