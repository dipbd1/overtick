using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Overtick.Models;

namespace Overtick.Core;

public sealed class DefinitionLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public DefinitionsFile Load()
    {
        foreach (var path in GetCandidatePaths())
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<DefinitionsFile>(json, Options) ?? new DefinitionsFile();
            }
        }

        var embedded = LoadEmbedded();
        if (embedded.Tweaks.Count > 0)
            return embedded;

        return new DefinitionsFile();
    }

    private static IEnumerable<string> GetCandidatePaths()
    {
        var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppContext.BaseDirectory;
        yield return Path.Combine(assemblyDir, "tweaks", "definitions.json");
        yield return Path.Combine(AppContext.BaseDirectory, "tweaks", "definitions.json");

        var dir = new DirectoryInfo(assemblyDir);
        for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent!)
        {
            var candidate = Path.Combine(dir.FullName, "tweaks", "definitions.json");
            yield return candidate;
        }
    }

    private static DefinitionsFile LoadEmbedded()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("definitions.json", StringComparison.OrdinalIgnoreCase));
        if (resourceName == null)
            return new DefinitionsFile();

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            return new DefinitionsFile();

        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        return JsonSerializer.Deserialize<DefinitionsFile>(json, Options) ?? new DefinitionsFile();
    }

    public TweakDefinition? GetDefinition(DefinitionsFile file, string id) =>
        file.Tweaks.FirstOrDefault(t => t.Id == id);
}
