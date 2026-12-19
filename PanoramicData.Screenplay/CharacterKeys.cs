using System.Text.RegularExpressions;

namespace PanoramicData.Screenplay;

/// <summary>Turns a character's name into the key that speeches refer to.</summary>
public static partial class CharacterKeys
{
	/// <summary>The key of a name: upper case, with runs of white space made single spaces and the ends trimmed.</summary>
	/// <param name="name">The name as written, such as <c>McCLANE</c>.</param>
	/// <returns>The key, such as <c>MCCLANE</c>.</returns>
	public static string Of(string name)
	{
		ArgumentNullException.ThrowIfNull(name);
		return Spaces().Replace(name.Trim(), " ").ToUpperInvariant();
	}

	[GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Spaces();
}
