namespace PanoramicData.Screenplay;

/// <summary>The limits on what the package reads.</summary>
public static class ScreenplayLimits
{
	/// <summary>
	/// The longest source accepted, in UTF-16 characters: 16 Mi characters, many times a full-length play. A longer
	/// source, or a text change that would make one, is refused with an <see cref="ArgumentException"/>.
	/// </summary>
	public static int MaxSourceLength { get; } = 16 * 1024 * 1024;

	internal static void Check(string source, string parameterName)
	{
		if (source.Length > MaxSourceLength)
		{
			throw new ArgumentException($"The source is {source.Length} characters, more than the {MaxSourceLength} accepted.", parameterName);
		}
	}
}
