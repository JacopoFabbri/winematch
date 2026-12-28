namespace WineMatch.Social.Models;

/// <summary>The part of the relation of Profiles that Social reads: may the viewer see the owner's posts.</summary>
public sealed record RelationRef(bool CanSeePrivate);
