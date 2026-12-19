namespace PanoramicData.Screenplay;

/// <summary>One line of a speech.</summary>
/// <param name="Text">The line as written, trimmed; a parenthetical keeps its brackets.</param>
/// <param name="IsParenthetical">Whether the line is a parenthetical, such as <c>(quietly)</c>.</param>
public sealed record SpeechLine(string Text, bool IsParenthetical);
