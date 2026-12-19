namespace PanoramicData.Screenplay;

/// <summary>A <c>Key: value</c> field of a Fountain title page.</summary>
/// <param name="Key">The key as written, such as <c>Title</c> or <c>Draft date</c>.</param>
/// <param name="Value">The value; indented continuation lines are joined with line feeds.</param>
public sealed record TitlePageField(string Key, string Value);
