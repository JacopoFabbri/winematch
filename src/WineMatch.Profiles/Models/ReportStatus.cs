namespace WineMatch.Profiles.Models;

/// <summary><see cref="ActionTaken"/>: the content was removed or the admin acted by hand (e.g. on the account).</summary>
public enum ReportStatus
{
    Open,
    Dismissed,
    ActionTaken,
}
