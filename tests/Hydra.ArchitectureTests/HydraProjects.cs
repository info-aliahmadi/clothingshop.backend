using System.Reflection;
using System.Xml.Linq;

namespace Hydra.ArchitectureTests;

internal static class HydraProjects
{
    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Hydra.slnx")))
                return dir.FullName;
        throw new DirectoryNotFoundException("Run the architecture suite from a checkout containing Hydra.slnx.");
    }

    private static readonly string Root = FindRoot();

    public static readonly Dictionary<string, string[]> References = Directory
        .EnumerateDirectories(Root, "Hydra.*")
        .SelectMany(dir => Directory.EnumerateFiles(dir, "*.csproj"))
        .ToDictionary(file => Path.GetFileNameWithoutExtension(file),
            file => XDocument.Load(file).Descendants("ProjectReference")
                .Select(element => (string?)element.Attribute("Include"))
                .OfType<string>().Select(ProjectName).ToArray());

    public static IEnumerable<string> SolutionProjects =>
        XDocument.Load(Path.Combine(Root, "Hydra.slnx")).Descendants("Project")
            .Select(element => ProjectName((string)element.Attribute("Path")!));

    private static string ProjectName(string path) =>
        Path.GetFileNameWithoutExtension(path.Replace('\\', '/'));

    public static IEnumerable<(string From, string To)> Edges =>
        References.SelectMany(pair => pair.Value.Select(target => (pair.Key, target)));

    public static IEnumerable<string> Apis => References.Keys.Where(IsApi);
    public static bool IsApi(string name) => name.EndsWith(".Api", StringComparison.Ordinal);
    public static bool IsCore(string name) => name.EndsWith(".Core", StringComparison.Ordinal);

    public static Assembly Load(string name) => Assembly.Load(new AssemblyName(name));
}
