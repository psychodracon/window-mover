using System.Text.Json;

namespace WindowMover.Classes;

/// <summary>
/// The current format of <c>data.dat</c>: a versioned JSON object holding the rules. Older formats
/// are upgraded by the classes in <c>Classes/Migrations</c> before this one reads the file.
/// </summary>
public sealed class RuleFile
{
    public const int CurrentVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public List<Rule> Rules { get; set; } = new List<Rule>();

    public static byte[] Serialize(IEnumerable<Rule> rules)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new RuleFile { Rules = rules.ToList() });
    }

    public static List<Rule> Deserialize(byte[] data)
    {
        RuleFile file = JsonSerializer.Deserialize<RuleFile>(data) ?? new RuleFile();
        if (file.Version != CurrentVersion)
            throw new InvalidDataException(String.Format("Unsupported rule file version {0}.", file.Version));
        return file.Rules;
    }
}
