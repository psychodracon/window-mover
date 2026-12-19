using System.ComponentModel;
using WindowMover.Classes.Migrations;

namespace WindowMover.Classes.Managers;

/// <summary>The user's rules, as shown in Settings, saved in <c>data.dat</c>.</summary>
public class RuleList
{
    /// <summary>Bound to the rules grid in Settings; change it only on the UI thread.</summary>
    public BindingList<Rule> Rules { get; private set; } = new BindingList<Rule>();

    private readonly string filePath;

    /// <summary>The rules saved in <c>data.dat</c> in the settings folder.</summary>
    public RuleList() : this(Path.Combine(Helpers.GetSettingsPath(), "data.dat"))
    {
    }

    /// <summary>The rules saved in the given file; loads it if it exists.</summary>
    public RuleList(string filePath)
    {
        this.filePath = filePath;
        Load();
    }

    public void Add(Rule rule)
    {
        if (Contains(rule.Name))
            throw new RuleExistsException(rule.Name);
        Rules.Add(rule);
    }

    /// <summary>Replaces the rule with the same id.</summary>
    public void Update(Rule rule)
    {
        int index = Rules.ToList().FindIndex(x => x.Id == rule.Id);
        if (index >= 0)
            Rules[index] = rule;
    }

    public bool Contains(string name)
    {
        return Rules.Any(x => x.Name == name);
    }

    public void Remove(Rule rule)
    {
        Rules.Remove(rule);
    }

    /// <summary>Moves a rule to another place in the list; later rules win when several match a window.</summary>
    public void Move(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= Rules.Count || to >= Rules.Count)
            return;

        Rule rule = Rules[from];
        Rules.RemoveAt(from);
        Rules.Insert(to, rule);
    }

    /// <summary>A copy of the rules, safe to read on another thread.</summary>
    public List<Rule> GetRules()
    {
        return Rules.ToList();
    }

    public bool Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        return Helpers.ByteArrayToFile(filePath, RuleFile.Serialize(Rules));
    }

    public bool Load()
    {
        if (!File.Exists(filePath))
            return true;

        RuleFileV1.UpgradeFile(filePath);

        byte[]? data = Helpers.FileToByteArray(filePath);
        if (data == null)
            return false;

        Rules = new BindingList<Rule>(RuleFile.Deserialize(data));
        return true;
    }
}
