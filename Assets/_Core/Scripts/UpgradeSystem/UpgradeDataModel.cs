using System;
using System.Collections.Generic;

[Serializable]
public class UpgradeEntry
{
    public UpgradeType Type;
    public int Level; // 0 = base (never upgraded)
}

[Serializable]
public class UpgradeDataModel
{
    public List<UpgradeEntry> Entries = new();

    public int GetLevel(UpgradeType type)
    {
        var e = Entries.Find(x => x.Type == type);
        return e?.Level ?? 0;
    }

    public void SetLevel(UpgradeType type, int level)
    {
        var e = Entries.Find(x => x.Type == type);
        if (e == null) Entries.Add(new UpgradeEntry { Type = type, Level = level });
        else e.Level = level;
    }

    /// <summary>Optional: seed all known types at level 0 so the JSON is self-documenting.</summary>
    public void EnsureAllTypes()
    {
        foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
            if (Entries.Find(x => x.Type == t) == null)
                Entries.Add(new UpgradeEntry { Type = t, Level = 0 });
    }
}

[Serializable]
public class UpgradeSystemJsonModel
{
    public UpgradeDataModel UpgradeDataModel = new();
}