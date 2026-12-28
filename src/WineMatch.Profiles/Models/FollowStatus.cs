namespace WineMatch.Profiles.Models;

/// <summary>Every profile is private: a follow starts as a request and counts only once the owner accepts it.</summary>
public enum FollowStatus
{
    Pending,
    Accepted,
}
