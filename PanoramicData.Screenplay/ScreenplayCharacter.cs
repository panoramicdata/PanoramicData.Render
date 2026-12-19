namespace PanoramicData.Screenplay;

/// <summary>A character who speaks in a script.</summary>
/// <param name="Key">The key that speeches refer to: the name in upper case with single spaces.</param>
/// <param name="Name">The name as first written in a cue, without an extension such as <c>(V.O.)</c>.</param>
public sealed record ScreenplayCharacter(string Key, string Name);
