using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class UpgradeSystemManager : MonoBehaviour
{
    public static UpgradeSystemManager Instance { get; private set; }

    [Header("Progression Data")]
    [SerializeField] private UpgradeProgressionSO UpgradeProgression;

    [Header("Runtime Save Data")]
    [SerializeField] private UpgradeDataModel upgradeData = new();

    /// <summary>Fires after a successful commit. (type, newLevel)</summary>
    public event Action<UpgradeType, int> OnUpgraded;

    /// <summary>Fires after the save has been loaded (or created).</summary>
    public event Action DataLoaded;

    private readonly string fileName = "UpgradeSystem/UpgradeData.json";
    [SerializeField] private string savePath = string.Empty;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        savePath = Path.Combine(Application.persistentDataPath, fileName);

        // Load HERE, in Awake — guaranteed to run before any Start() in the scene.
        CheckAndRetrieveUpgradeData();
    }

    // ---------------------------------------------------------------------
    // Persistence
    // ---------------------------------------------------------------------

    private void CheckAndRetrieveUpgradeData()
    {
        if (File.Exists(savePath))
        {
            UpgradeSystemJsonModel model = JsonFile.Read<UpgradeSystemJsonModel>(savePath);
            upgradeData = model?.UpgradeDataModel ?? new();
        }
        else
        {
            upgradeData = new();
            SaveData();
        }

        DataLoaded?.Invoke();
    }

    public void SaveData()
    {
        if (string.IsNullOrEmpty(savePath)) return;

        var model = new UpgradeSystemJsonModel { UpgradeDataModel = upgradeData };
        JsonFile.Write(savePath, model);
    }

    public UpgradeDataModel GetCurrentUpgradeData() => upgradeData;

    // ---------------------------------------------------------------------
    // Lookup
    // ---------------------------------------------------------------------

    private UpgradeDataSet FindSet(UpgradeType type)
    {
        if (UpgradeProgression == null)
        {
            Debug.LogError($"{nameof(UpgradeSystemManager)}: UpgradeProgression SO is not assigned.");
            return null;
        }
        var set = UpgradeProgression.UpgradeProgression.Find(s => s.UpgradeType == type);
        if (set == null)
            Debug.LogError($"Upgrade '{type}' has no entry in {UpgradeProgression.name}.");
        return set;
    }

    public int GetLevel(UpgradeType type) => upgradeData.GetLevel(type);

    public bool IsMaxed(UpgradeType type)
    {
        var set = FindSet(type);
        if (set == null || set.Levels.Count == 0) return true;
        return upgradeData.GetLevel(type) >= set.Levels.Count - 1;
    }

    public float GetValue(UpgradeType type)
    {
        var set = FindSet(type);
        if (set == null || set.Levels.Count == 0) return 0f;

        int level = upgradeData.GetLevel(type);
        if (level < 0 || level >= set.Levels.Count) return 0f;
        return set.Levels[level].Value;
    }

    public float GetNextValue(UpgradeType type)
    {
        var set = FindSet(type);
        if (set == null || set.Levels.Count == 0) return 0f;

        int level = upgradeData.GetLevel(type);
        int next = level + 1;
        if (next >= set.Levels.Count) return GetValue(type);
        return set.Levels[next].Value;
    }

    public int GetCost(UpgradeType type)
    {
        var set = FindSet(type);
        if (set == null || set.Levels.Count == 0) return -1;

        int level = upgradeData.GetLevel(type);
        int next = level + 1;
        if (next >= set.Levels.Count) return -1;
        return set.Levels[next].Cost;
    }

    // ---------------------------------------------------------------------
    // Quote / commit
    // ---------------------------------------------------------------------

    public int QuoteUpgrade(UpgradeType type) => GetCost(type);

    public bool CommitUpgrade(UpgradeType type)
    {
        var set = FindSet(type);
        if (set == null || set.Levels.Count == 0) return false;

        int level = upgradeData.GetLevel(type);
        int next = level + 1;
        if (next >= set.Levels.Count) return false; // maxed

        upgradeData.SetLevel(type, next);
        SaveData();
        OnUpgraded?.Invoke(type, next);
        return true;
    }

    // ---------------------------------------------------------------------
    // UI builder
    // ---------------------------------------------------------------------

    public List<UpgradeUIData> BuildUpgradeUIData()
    {
        var list = new List<UpgradeUIData>();
        if (UpgradeProgression == null) return list;

        foreach (var set in UpgradeProgression.UpgradeProgression)
        {
            var type = set.UpgradeType;
            int level = upgradeData.GetLevel(type);
            bool maxed = level >= set.Levels.Count - 1;

            list.Add(new UpgradeUIData(
                upgradeName: type.ToString(),
                level: level,
                value: GetValue(type),
                nextValue: GetNextValue(type),
                cost: maxed ? -1 : set.Levels[level + 1].Cost,
                isMaxed: maxed,
                upgradeType: type
            ));
        }
        return list;
    }
}

public class UpgradeUIData
{
    public string upgradeName;
    public int level;        // current upgrade tier (0 = base)
    public float value;      // current stat value
    public float nextValue;  // stat value after next purchase
    public int cost;         // next purchase cost; -1 if maxed
    public bool isMaxed;
    public UpgradeType upgradeType;

    public UpgradeUIData(string upgradeName, int level, float value, float nextValue,
                         int cost, bool isMaxed, UpgradeType upgradeType)
    {
        this.upgradeName = upgradeName;
        this.level = level;
        this.value = value;
        this.nextValue = nextValue;
        this.cost = cost;
        this.isMaxed = isMaxed;
        this.upgradeType = upgradeType;
    }
}