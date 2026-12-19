namespace PanoramicData.Screenplay;

/// <summary>A title page as read, and the line the body starts at.</summary>
internal sealed record ParsedTitle(IReadOnlyList<TitlePageField> Fields, TextRange? Range, int BodyStart);
