namespace WineMatch.Profiles.Models;

/// <summary>Optional: a profile without gender has null. Saved as text: renaming a value is a breaking change.</summary>
public enum Gender
{
    Man,
    Woman,
    NonBinary,
}
