using System.ComponentModel;
using WindowMover.Classes.Migrations;

namespace WindowMover.Classes.Managers;

/// <summary>The user's rules, as shown in Settings, saved in <c>data.dat</c>.</summary>
public class RuleList
{
    /// <summary>Bound to the rules grid in Settings; change it only on the UI thread.</summary>
    public BindingList<Rule> Rules { get; private set; } = new BindingList<Rule>();

    private static string FilePath => Path.Combine(Helpers.GetSettingsPath(), "data.dat");

    public RuleList()
    {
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

    /// <summary>A copy of the rules, safe to read on another thread.</summary>
    public List<Rule> GetRules()
    {
        return Rules.ToList();
    }

    public bool Save()
    {
        Directory.CreateDirectory(Helpers.GetSettingsPath());
        return Helpers.ByteArrayToFile(FilePath, RuleFile.Serialize(Rules));
    }

    public bool Load()
    {
        if (!Directory.Exists(Helpers.GetSettingsPath()))
            return true;

        RuleFileV1.UpgradeFile(FilePath);

        byte[]? data = Helpers.FileToByteArray(FilePath);
        if (data == null)
            return false;

        Rules = new BindingList<Rule>(RuleFile.Deserialize(data));
        return true;
    }
}
