using System.Text.Json;
using System.Text.Json.Serialization;

namespace PanoramicData.Screenplay;

/// <summary>
/// A script's direction abbreviations: letters that Tab completes into a stage direction. Hosts store and edit the list;
/// it serialises to JSON as an array of entries.
/// </summary>
public sealed class AbbreviationList
{
	private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
	{
		WriteIndented = true,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		Converters = { new JsonStringEnumConverter() }
	};

	/// <summary>Creates a list.</summary>
	/// <param name="entries">The entries, in order.</param>
	/// <exception cref="ArgumentException">An entry has no abbreviation, an abbreviation that is not all letters, or no wording.</exception>
	public AbbreviationList(IEnumerable<DirectionAbbreviation> entries)
	{
		ArgumentNullException.ThrowIfNull(entries);
		Entries = [.. entries];
		foreach (var entry in Entries)
		{
			Check(entry);
		}
	}

	/// <summary>The entries, in order.</summary>
	public IReadOnlyList<DirectionAbbreviation> Entries { get; }

	/// <summary>The default list: Enter, Exit, Blackout, Lights, Sound, Pause, Crosses, Sits and Stands.</summary>
	public static AbbreviationList Defaults { get; } = new(DefaultEntries());

	/// <summary>The entry Tab completes typed letters into: the longest abbreviation the letters start with, ignoring case.</summary>
	/// <param name="typed">The letters typed.</param>
	/// <returns>The entry, or <see langword="null"/> when none matches.</returns>
	public DirectionAbbreviation? Find(string typed)
	{
		ArgumentNullException.ThrowIfNull(typed);
		DirectionAbbreviation? best = null;
		foreach (var entry in Entries)
		{
			if (typed.StartsWith(entry.Abbreviation, StringComparison.OrdinalIgnoreCase) && entry.Abbreviation.Length > (best?.Abbreviation.Length ?? 0))
			{
				best = entry;
			}
		}

		return best;
	}

	/// <summary>The entry with exactly an abbreviation, ignoring case.</summary>
	/// <param name="abbreviation">The abbreviation.</param>
	/// <returns>The first such entry, or <see langword="null"/>.</returns>
	public DirectionAbbreviation? Get(string abbreviation) =>
		Entries.FirstOrDefault(entry => string.Equals(entry.Abbreviation, abbreviation, StringComparison.OrdinalIgnoreCase));

	/// <summary>A list with an entry added, or replacing the entry with the same abbreviation.</summary>
	/// <param name="entry">The entry.</param>
	/// <returns>The new list.</returns>
	public AbbreviationList With(DirectionAbbreviation entry)
	{
		ArgumentNullException.ThrowIfNull(entry);
		var index = Entries.ToList().FindIndex(existing => string.Equals(existing.Abbreviation, entry.Abbreviation, StringComparison.OrdinalIgnoreCase));
		var entries = Entries.ToList();
		if (index < 0)
		{
			entries.Add(entry);
		}
		else
		{
			entries[index] = entry;
		}

		return new AbbreviationList(entries);
	}

	/// <summary>The list as JSON: an array of entries.</summary>
	/// <returns>The JSON.</returns>
	public string ToJson() => JsonSerializer.Serialize(Entries, _json);

	/// <summary>Reads a list written by <see cref="ToJson"/>.</summary>
	/// <param name="json">The JSON.</param>
	/// <returns>The list.</returns>
	/// <exception cref="JsonException">The JSON is not an array of entries.</exception>
	public static AbbreviationList FromJson(string json)
	{
		ArgumentNullException.ThrowIfNull(json);
		var entries = JsonSerializer.Deserialize<List<DirectionAbbreviation>>(json, _json) ?? throw new JsonException("Expected an array of entries.");
		return new AbbreviationList(entries);
	}

	private static void Check(DirectionAbbreviation entry)
	{
		ArgumentNullException.ThrowIfNull(entry);
		if (string.IsNullOrEmpty(entry.Abbreviation) || !entry.Abbreviation.All(char.IsLetter))
		{
			throw new ArgumentException($"The abbreviation '{entry.Abbreviation}' must be one or more letters.", nameof(entry));
		}

		if (string.IsNullOrEmpty(entry.Modern?.One) || string.IsNullOrEmpty(entry.Classic?.One))
		{
			throw new ArgumentException($"The abbreviation '{entry.Abbreviation}' needs Modern and Classic wording.", nameof(entry));
		}
	}

	private static IEnumerable<DirectionAbbreviation> DefaultEntries()
	{
		var enter = Movement("e", "Enter", new("{who} enters.", "{who} enter.", "They all enter."), new("Enter {who}.", "Enter {who}.", "Enter all."), WhoOrder.OffStage);
		var exit = Movement("x", "Exit", new("{who} exits.", "{who} exit.", "They all exit."), new("Exit {who}.", "Exeunt {who}.", "Exeunt."), WhoOrder.RecentSpeaker);
		var crosses = new DirectionWording("{who} crosses {caret}", "{who} cross {caret}", "They all cross {caret}");
		var sits = new DirectionWording("{who} sits.", "{who} sit.", "They all sit.");
		var stands = new DirectionWording("{who} stands.", "{who} stand.", "They all stand.");
		return
		[
			enter,
			enter with { Abbreviation = "en" },
			exit,
			exit with { Abbreviation = "ex" },
			Plain("b", "Blackout", "Blackout."),
			Plain("l", "Lights", "Lights {caret}"),
			Plain("s", "Sound", "Sound {caret}"),
			Plain("p", "Pause", "Pause."),
			Movement("c", "Crosses", crosses, crosses, WhoOrder.RecentSpeaker),
			Movement("si", "Sits", sits, sits, WhoOrder.RecentSpeaker),
			Movement("st", "Stands", stands, stands, WhoOrder.RecentSpeaker)
		];
	}

	private static DirectionAbbreviation Movement(string abbreviation, string name, DirectionWording modern, DirectionWording classic, WhoOrder order) => new()
	{
		Abbreviation = abbreviation,
		Name = name,
		Modern = modern,
		Classic = classic,
		AsksWho = true,
		WhoFirst = order
	};

	private static DirectionAbbreviation Plain(string abbreviation, string name, string wording) => new()
	{
		Abbreviation = abbreviation,
		Name = name,
		Modern = new DirectionWording(wording),
		Classic = new DirectionWording(wording)
	};
}
