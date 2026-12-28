using System.Text.RegularExpressions;

namespace WineMatch.ServiceDefaults.Tests;

/// <summary>
/// The rules of the dotnet-code-style skill that the build cannot check, read from the sources under src: explicit
/// constructors, interfaces in INT folders, one type per file, no types nested in the classes with dependencies.
/// The expression-bodied members are refused by the build itself (.editorconfig).
/// </summary>
public sealed partial class CodeStyleTests
{
    private static readonly string[] RoleFolders = ["Services", "SubServices", "Repositories", "Clients", "Mappers"];

    private static readonly Lazy<IReadOnlyList<SourceFile>> Sources = new(ReadSources);

    [Fact]
    public void Classes_HaveNoPrimaryConstructor()
    {
        var offenders = Sources.Value.Where(HasPrimaryConstructor).Select(PathOf).ToList();

        Assert.True(offenders.Count == 0, "Primary constructors in: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Interfaces_LiveInIntFolders()
    {
        var offenders = Sources.Value.Where(DeclaresInterface).Where(IsOutsideInt).Select(PathOf).ToList();

        Assert.True(offenders.Count == 0, "Interfaces outside an INT folder: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Files_HoldOneTypeEach()
    {
        var offenders = Sources.Value.Where(HasManyTypes).Select(PathOf).ToList();

        Assert.True(offenders.Count == 0, "Files with more than one type: " + string.Join(", ", offenders));
    }

    [Fact]
    public void ClassesWithDependencies_DeclareNoNestedTypes()
    {
        var offenders = Sources.Value.Where(IsInRoleFolder).Where(HasNestedType).Select(PathOf).ToList();

        Assert.True(offenders.Count == 0, "Nested types in: " + string.Join(", ", offenders));
    }

    private static List<SourceFile> ReadSources()
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        List<SourceFile> files = [];
        foreach (var path in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(src, path);
            var parts = relative.Split(Path.DirectorySeparatorChar);
            if (parts.Contains("obj") || parts.Contains("bin") || parts.Contains("Migrations"))
            {
                continue;
            }

            files.Add(new SourceFile(relative, parts, File.ReadAllText(path)));
        }

        return files;
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "WineMatch.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("WineMatch.slnx not found above the test output.");
    }

    private static bool HasPrimaryConstructor(SourceFile file) => PrimaryConstructor().IsMatch(file.Text);

    private static bool DeclaresInterface(SourceFile file) => InterfaceDeclaration().IsMatch(file.Text);

    private static bool IsOutsideInt(SourceFile file) => !file.Folders.Contains("INT");

    private static bool HasManyTypes(SourceFile file) => TopLevelType().Count(file.Text) > 1;

    private static bool IsInRoleFolder(SourceFile file) => file.Folders.Any(RoleFolders.Contains);

    private static bool HasNestedType(SourceFile file) => NestedType().IsMatch(file.Text);

    private static string PathOf(SourceFile file) => file.Path;

    /// <summary>A class (not a record class) with a parameter list after its name.</summary>
    [GeneratedRegex(@"(?<!record\s+)\bclass\s+\w+(<[^>]*>)?\s*\(", RegexOptions.Multiline)]
    private static partial Regex PrimaryConstructor();

    [GeneratedRegex(@"^[ \t]*(public|internal)[ \t]+(partial[ \t]+)?interface[ \t]+\w+", RegexOptions.Multiline)]
    private static partial Regex InterfaceDeclaration();

    /// <summary>File-scoped namespaces: a top-level type starts at the beginning of the line.</summary>
    [GeneratedRegex(@"^(public|internal|file)\s+((sealed|static|abstract|partial|readonly)\s+)*(class|record|struct|enum|interface)\s+\w+", RegexOptions.Multiline)]
    private static partial Regex TopLevelType();

    /// <summary>An indented type declaration: nested in another type (namespaces are file-scoped).</summary>
    [GeneratedRegex(@"^[ \t]+(public|private|internal|protected)[ \t]+((sealed|static|abstract|partial|readonly)[ \t]+)*(class|record|struct|enum|interface)[ \t]+\w+", RegexOptions.Multiline)]
    private static partial Regex NestedType();

    private sealed record SourceFile(string Path, string[] Folders, string Text);
}
