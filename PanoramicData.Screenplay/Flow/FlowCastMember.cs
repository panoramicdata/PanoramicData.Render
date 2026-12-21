namespace PanoramicData.Screenplay;

/// <summary>A character the host knows of, who may not have spoken yet.</summary>
/// <param name="Name">The name, written in capitals in cues, such as <c>CINDERELLA</c>.</param>
/// <param name="ShortName">A short name that picks the character too, such as <c>CINDERS</c>.</param>
public sealed record FlowCastMember(string Name, string? ShortName = null);
