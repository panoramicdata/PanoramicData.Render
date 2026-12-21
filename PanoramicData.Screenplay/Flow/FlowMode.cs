namespace PanoramicData.Screenplay;

/// <summary>Where the flow grammar is: what the next key means.</summary>
public enum FlowMode
{
	/// <summary>Writing: keys do what they always do. Return twice opens a new block.</summary>
	Text,

	/// <summary>At a new block: a letter picks a speaker or a direction, Space the other speaker of a two-hander, Tab a free direction and Return the structure menu.</summary>
	Block,

	/// <summary>A letter or two typed at a new block: the same letter again cycles, Space accepts the speaker and Tab completes a direction.</summary>
	Typed,

	/// <summary>A new character's name being typed: Return writes it as a cue.</summary>
	NewCharacter,

	/// <summary>A speaker accepted and their speech empty: Backspace goes back to the pick.</summary>
	Speech,

	/// <summary>A free stage direction started with Tab alone.</summary>
	Direction,

	/// <summary>A direction asking who: letters pick, <c>,</c> or <c>&amp;</c> adds another, <c>*</c> means everyone and Return writes it.</summary>
	Who,

	/// <summary>The structure menu: Return moves down it, and Space, Tab or an item's letter writes the item.</summary>
	Structure
}
