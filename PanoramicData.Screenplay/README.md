# PanoramicData.Screenplay

[![NuGet](https://img.shields.io/nuget/v/PanoramicData.Screenplay)](https://www.nuget.org/packages/PanoramicData.Screenplay/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

A model of screenplays and stage plays written in [Fountain](https://fountain.io/syntax/), for servers and editors.
It has no UI, no storage and no dependencies, and supports .NET 11.0.
[PanoramicData.Render](https://www.nuget.org/packages/PanoramicData.Render/) reads scripts through it to print them.

- **An element model.** A script is a title page and a list of blocks. Each block has a kind (`Act`, `Scene`, `Speech`,
  `Direction`, `Entrance`, `Exit`, `Song`, `Interval`, `EndOf`, `Note` or `PageBreak`), the Fountain form it was
  written in, its range in the source, its text, and for a speech the character's key, the extension and the lines.
- **Stable block ids.** Ids survive edits: an unchanged or edited block keeps its id, the first part of a split block
  keeps the id of the whole, and a new block gets a new id. Assignment is deterministic.
- **One parser and one writer.** The parser accepts both the stage conventions of PanoramicData.Render and
  outline-style scripts. The writer emits the PanoramicData.Render dialect.
- **Text changes.** A change is a range and its new text. Changes apply and invert, and a document re-reads only the
  blocks a change touched.
- **Writing with flow.** A keystroke grammar, speaker ranking and direction abbreviations, with conformance fixtures.
- **Compare.** Two versions are compared block by block: added, removed, moved and changed. Speakers are compared by
  key.

## Quick start

```csharp
using PanoramicData.Screenplay;

var document = ScreenplayDocument.Parse(File.ReadAllText("stage.fountain"));
foreach (var block in document.Blocks)
{
	Console.WriteLine($"{block.Id} {block.Kind}: {block.Text}");
}

// A keystroke: insert text at an offset.
var change = new TextChange(120, 0, "Lights fade. ");
var edited = document.Apply(change);
var undo = change.Invert(document.Source);

foreach (var difference in ScreenplayComparer.Compare(document, edited))
{
	Console.WriteLine($"{difference.Change}: {difference.After?.Text ?? difference.Before?.Text}");
}

var fountain = FountainWriter.Write(edited);
```

## What is read

| Written | Kind | Form |
| --- | --- | --- |
| `Key: value` lines at the start, with indented continuation lines | The title page | |
| `>ACT ONE<`, `>ACT 2<`, `>ACT III<`, or a `# Act One` section | `Act` | `Centered`, `Section` |
| `.SCENE 1`, `INT. KITCHEN - NIGHT`, `EXT.`, `EST.`, `I/E.`, or a `##` section | `Scene` | `Heading`, `Section` |
| A cue in capitals, or forced with `@`, directly above dialogue; `^` marks dual dialogue | `Speech` | `Dialogue` |
| An action paragraph, forced with `!` where needed | `Direction` | `Action` |
| `Enter ANA.`, `Exit ANA.`, `Exeunt.`, `ANA enters.`, `ANA and SAM exit.`, `They all exit.` | `Entrance`, `Exit` | `Action` |
| `CUT TO:`, `FADE OUT.`, or forced with `>` | `Direction` | `Transition` |
| Other centred text, such as `>CHARACTERS<` | `Direction` | `Centered` |
| `~` lyric lines | `Song` | `Lyric` |
| `>INTERVAL<` | `Interval` | `Centered` |
| `>END OF ACT ONE<`, `>CURTAIN<`, `>THE END<` | `EndOf` | `Centered` |
| `= synopsis`, or a `[[note]]` on lines of its own | `Note` | `Synopsis`, `Note` |
| `===` | `PageBreak` | `PageBreak` |

Notes within other text and the boneyard (`/* */`) are left out of the text. Byte-order marks are skipped, and any line
ending is accepted (`\r\n`, `\n`, `\r` and the other Unicode line endings), mixed within one source.

## Writing with flow

`FlowGrammar` is the keystroke grammar of a script editor: a pure state machine over keys, the Fountain text, the caret,
the cast and the abbreviation list, whose output is text changes. An editor keeps a `FlowState`, passes each key to
`FlowGrammar.Press` and applies the changes it returns; `FlowGrammar.Suggest` gives the listbox options, the ghost text,
a prompt and a screen-reader announcement.

```csharp
var context = new FlowContext { Cast = [new FlowCastMember("CINDERELLA"), new FlowCastMember("BUTTONS")] };
var state = FlowGrammar.Begin(source, caret);
var result = FlowGrammar.Press(state, FlowKey.Enter, context);
editor.Apply(result.Changes);
state = result.State;
```

- **Return** continues the element: a new verse line, or a new lyric line. **Return twice** opens a new block.
- At a new block, **a letter then Space** picks the speaker and writes the cue. **The same letter again** cycles to
  the next by frequency, before Space; **two different letters** narrow by prefix. A name that matches no one is added
  as a new character with Return. **Space alone** picks the other speaker of a two-hander.
- **A letter or two then Tab** completes a stage direction from the `AbbreviationList`; the longest match wins.
  Directions that take characters ask who: letters pick, `,` or `&` adds another, `*` means everyone, and Return writes
  it in the script's `DirectionConvention`, Modern (`CINDERELLA exits.`) or Classic (`Exit CINDERELLA.`). **Tab alone**
  starts a free direction.
- **A third Return** opens the structure menu (`StructureMenu`): End of scene, Interval, End of act, Song, Curtain and
  The end, leaving out what does not fit. Further Returns move down it; Space or an item's letter writes it.
- **Undo** takes back the last automatic choice first, and **Backspace** in an empty speech goes back to the pick.
- Pasted text is never put through the grammar.

`SpeakerRanking` orders the candidates: the most recent speaker in the scene if on stage; the others on stage; the
scene's cast off stage; everyone else; each by the lines they speak, then by name. The previous speaker goes last. Who is
on stage is read from the entrances and exits.

The conformance fixtures are in the package, in `fixtures/flow`: JSON files of cases, each with the text (`|` marks the
caret), the keys (`{Enter}`, `{Tab}`, `{Backspace}`, `{Escape}`, `{Undo}`, `{Paste:text}`, `{Choose:n}` and typed
characters) and the expected text, mode and suggestion. Another implementation of the grammar, such as the JavaScript one
in PanoramicData.Blazor, runs the same cases.

## Input limits

- A source may be at most `ScreenplayLimits.MaxSourceLength` characters (16 Mi UTF-16 characters). A longer source, or a
  change that would make one, is refused with an `ArgumentException`.
- Reading is linear in the length of the source. The regular expressions are bounded to single lines and have timeouts.
- Applying a change re-reads the source's lines to find what changed, then re-parses only the blocks between the blank
  lines around the change. A change to the title page re-reads the whole script, and one that opens or closes a
  boneyard or note re-reads every line it hides or shows.
- Carrying ids across a whole new version compares unchanged blocks in order, up to a million block pairs; beyond that,
  blocks between unchanged runs are paired in order.

## Licence

MIT.
