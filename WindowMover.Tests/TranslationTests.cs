using System.Text.Json;
using System.Text.RegularExpressions;

namespace WindowMover.Tests;

public partial class TranslationTests
{
    private static readonly string[] Languages = ["en-US", "pl-PL"];

    private static string ResourcePath(string language) => Path.Combine(AppContext.BaseDirectory, "Resources", $"{language}.json");

    private static SortedSet<string> Keys(string language)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(ResourcePath(language)));
        SortedSet<string> keys = new SortedSet<string>(StringComparer.Ordinal);
        Collect(document.RootElement, "", keys);
        return keys;
    }

    private static void Collect(JsonElement element, string prefix, SortedSet<string> keys)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            string key = prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}";
            if (property.Value.ValueKind == JsonValueKind.Object)
                Collect(property.Value, key, keys);
            else
                keys.Add(key);
        }
    }

    private static string SourceFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "WindowMover.slnx")))
            folder = folder.Parent;
        return Path.Combine(folder?.FullName ?? throw new DirectoryNotFoundException("Repository root not found."), "WindowMover");
    }

    [Fact]
    public void Every_language_has_the_same_keys()
    {
        SortedSet<string> english = Keys("en-US");

        foreach (string language in Languages.Skip(1))
        {
            SortedSet<string> other = Keys(language);
            Assert.Equal([], english.Except(other));
            Assert.Equal([], other.Except(english));
        }
    }

    [Fact]
    public void Every_key_the_code_uses_exists()
    {
        SortedSet<string> english = Keys("en-US");
        SortedSet<string> used = new SortedSet<string>(StringComparer.Ordinal);

        foreach (string file in Directory.EnumerateFiles(SourceFolder(), "*.cs", SearchOption.AllDirectories))
        {
            string code = File.ReadAllText(file);
            foreach (Match match in UsedKey().Matches(code))
                used.Add(match.Groups["key"].Value);
        }

        Assert.NotEmpty(used);
        Assert.Equal([], used.Except(english));
    }

    // localizer.GetString("key", ...) and Tag = "l10n:key", the two ways the code names a key.
    [GeneratedRegex("""(?:GetString\(\s*"|"l10n[:.])(?<key>[A-Za-z0-9_.]+)"?""")]
    private static partial Regex UsedKey();
}
