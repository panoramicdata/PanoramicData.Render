namespace PanoramicData.Screenplay.Test;

/// <summary>
/// A small deterministic number generator (SplitMix64) for the property tests, so that a seed always gives the same
/// edits on every runtime and platform. It is not for anything that needs unpredictability.
/// </summary>
internal sealed class TestRandom(ulong seed)
{
	private ulong _state = seed;

	/// <summary>A number from zero up to, but not including, <paramref name="maximum"/>.</summary>
	public int Next(int maximum) => maximum <= 0 ? 0 : (int)(NextValue() % (ulong)maximum);

	/// <summary>A number from <paramref name="minimum"/> up to, but not including, <paramref name="maximum"/>.</summary>
	public int Next(int minimum, int maximum) => minimum + Next(maximum - minimum);

	private ulong NextValue()
	{
		_state += 0x9E3779B97F4A7C15UL;
		var value = _state;
		value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
		value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
		return value ^ (value >> 31);
	}
}
