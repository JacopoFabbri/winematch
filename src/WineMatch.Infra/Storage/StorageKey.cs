namespace WineMatch.Infra.Storage;

/// <summary>
/// Rules for storage keys, the same for every driver: relative paths of segments made of lowercase letters,
/// digits, '.', '_' and '-', separated by '/'. No empty, "." or ".." segment, so a key never leaves its root.
/// </summary>
public static class StorageKey
{
    public const int MaxLength = 512;

    /// <summary>Suffix reserved by the local driver for the content type of a file.</summary>
    internal const string MetadataSuffix = ".meta";

    /// <summary>Throws <see cref="ArgumentException"/> when the key does not follow the rules.</summary>
    public static void Validate(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (key.Length > MaxLength)
        {
            throw new ArgumentException($"Storage key longer than {MaxLength} characters.", nameof(key));
        }

        if (key.EndsWith(MetadataSuffix, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Storage keys cannot end with '{MetadataSuffix}'.", nameof(key));
        }

        foreach (var segment in key.Split('/'))
        {
            if (!IsValidSegment(segment))
            {
                throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));
            }
        }
    }

    private static bool IsValidSegment(string segment)
    {
        if (segment.Length == 0 || segment == "." || segment == "..")
        {
            return false;
        }

        foreach (var c in segment)
        {
            if (!IsAllowed(c))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAllowed(char c)
    {
        return c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '.' or '_' or '-';
    }
}
