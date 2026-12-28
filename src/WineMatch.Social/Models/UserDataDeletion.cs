namespace WineMatch.Social.Models;

/// <summary><see cref="PostIds"/> are the deleted posts of the user: the gateway deletes their photos.</summary>
public sealed record UserDataDeletion(int Posts, int Tags, int Likes, int Comments, IReadOnlyList<Guid> PostIds);
