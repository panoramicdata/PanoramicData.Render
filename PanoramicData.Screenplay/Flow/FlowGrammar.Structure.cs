namespace PanoramicData.Screenplay;

public static partial class FlowGrammar
{
	// The structure menu: Return moves down it; Space, Tab or an item's letter writes an item; any other letter leaves it
	// and starts a pick; Escape or Backspace closes it.
	private static FlowResult Structure(Step step)
	{
		var items = StructureMenu.Items(step.Reading.Position);
		if (items.Count == 0)
		{
			return step.Switch(FlowMode.Block);
		}

		var index = step.State.MenuIndex % items.Count;
		return step.Key.Kind switch
		{
			FlowKeyKind.Enter => Done(step.State, step.State with { MenuIndex = (index + 1) % items.Count }, true),
			FlowKeyKind.Character => StructureCharacter(step, items, index),
			FlowKeyKind.Tab => WriteItem(step.State, items[index]),
			FlowKeyKind.Choose => step.Index >= 0 && step.Index < items.Count ? WriteItem(step.State, items[step.Index]) : step.Swallow(),
			_ => step.Switch(FlowMode.Block)
		};
	}

	private static FlowResult StructureCharacter(Step step, IReadOnlyList<StructureItem> items, int index)
	{
		if (step.Is(' '))
		{
			return WriteItem(step.State, items[index]);
		}

		var item = items.FirstOrDefault(item => string.Equals(item.Letter, step.Key.Text, StringComparison.OrdinalIgnoreCase));
		return item is null
			? Block(new Step(Same(step.State, FlowMode.Block), step.Key, step.Context))
			: WriteItem(step.State, item);
	}

	// Writes an item. One that ends something opens the menu again at a new block, to offer what comes next.
	private static FlowResult WriteItem(FlowState state, StructureItem item)
	{
		if (!item.Reopens)
		{
			return Done(state, Insert(state, item.Text, FlowMode.Text) with { Before = state }, true);
		}

		var caret = state.Caret + item.Text.Length + 2;
		var text = Separate(state.Text.Insert(state.Caret, item.Text + "\n\n"), caret);
		var mode = StructureMenu.Items(text, caret).Count > 0 ? FlowMode.Structure : FlowMode.Block;
		return Done(state, At(text, caret, mode) with { Before = state }, true);
	}
}
