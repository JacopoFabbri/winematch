namespace WineMatch.Infra.Storage;

public sealed class LocalStorageOptions
{
    /// <summary>Root folder of the files. Created at the first write if missing.</summary>
    public string? RootPath { get; set; }
}
