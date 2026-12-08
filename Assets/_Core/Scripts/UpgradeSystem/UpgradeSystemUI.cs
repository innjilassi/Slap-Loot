using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class UpgradeSystemUI : MonoBehaviour
{
    [SerializeField] private GameObject      panel;
    [SerializeField] private Transform       contentUIParent;
    [SerializeField] private UpgradeUIItem   upgradeUIItemRef;
    [SerializeField] private TextMeshProUGUI availableCashText;

    [SerializeField] private PlayerWallet    playerWallet;

    private UpgradeSystemManager upgradeSystemManager;
    private readonly List<UpgradeUIItem> spawnedItems = new();
    private bool built;

    private void Awake()
    {
        if (playerWallet != null)
            playerWallet.CashChanged += OnCashChanged;
    }

    private void Start()
    {
        upgradeSystemManager = UpgradeSystemManager.Instance;
        if (upgradeSystemManager == null)
        {
            Debug.LogError("[UpgradeSystemUI] UpgradeSystemManager.Instance is null!");
            return;
        }

        // Safety net: if the manager loaded before we existed, build now.
        // If it loads after, DataLoaded will trigger the build.
        upgradeSystemManager.DataLoaded += OnDataLoaded;

        BuildUpgradeUI();
        built = true;
    }

    private void OnDestroy()
    {
        if (playerWallet != null)
            playerWallet.CashChanged -= OnCashChanged;

        if (upgradeSystemManager != null)
            upgradeSystemManager.DataLoaded -= OnDataLoaded;
    }

    private void OnDataLoaded()
    {
        // Data (re)loaded — rebuild so the UI reflects the fresh save.
        BuildUpgradeUI();
    }

    // ---------------------------------------------------------------------
    // Build / refresh
    // ---------------------------------------------------------------------

    private void OnCashChanged(int totalCash)
    {
        RefreshCashLabel();
        RefreshAffordability();
    }

    private void RefreshCashLabel()
    {
        if (availableCashText == null || playerWallet == null) return;
        availableCashText.SetText($"${playerWallet.Cash.ToString()}");
    }

    private void ClearContent()
    {
        spawnedItems.Clear();
        for (int i = contentUIParent.childCount - 1; i >= 0; i--)
            Destroy(contentUIParent.GetChild(i).gameObject);
    }

    private void BuildUpgradeUI()
    {
        if (upgradeSystemManager == null || contentUIParent == null || upgradeUIItemRef == null)
            return;

        ClearContent();

        var items = upgradeSystemManager.BuildUpgradeUIData();
        foreach (var data in items)
        {
            var item = Instantiate(upgradeUIItemRef, contentUIParent);
            item.gameObject.SetActive(true);
            item.SetData(data, OnItemBuyClicked);
            spawnedItems.Add(item);
        }

        RefreshAffordability();
        RefreshCashLabel();
    }

    private void RefreshAffordability()
    {
        int cash = playerWallet != null ? playerWallet.Cash : 0;
        foreach (var item in spawnedItems)
        {
            if (item == null || item.Data == null) continue;
            bool canAfford = !item.Data.isMaxed && cash >= item.Data.cost;
            item.SetAffordable(canAfford);
        }
    }

    // ---------------------------------------------------------------------
    // Purchase
    // ---------------------------------------------------------------------

    private void OnItemBuyClicked(UpgradeUIItem item)
    {
        if (item == null || item.Data == null) return;
        if (item.Data.isMaxed) return;

        int cost = item.Data.cost;
        if (cost <= 0) return;

        if (playerWallet == null)
        {
            Debug.LogWarning("[UpgradeSystemUI] playerWallet not assigned.");
            return;
        }

        if (!playerWallet.TrySpendCash(cost))
        {
            Debug.Log($"[UpgradeSystemUI] Not enough cash for {item.Data.upgradeName} " +
                      $"(cost {cost}, have {playerWallet.Cash}).");
            return;
        }

        if (!upgradeSystemManager.CommitUpgrade(item.Data.upgradeType))
        {
            Debug.LogError($"[UpgradeSystemUI] Commit failed for {item.Data.upgradeName}; refunding {cost}.");
            playerWallet.AddCash(cost);
            return;
        }

        BuildUpgradeUI();
    }

    // ---------------------------------------------------------------------
    // Panel control
    // ---------------------------------------------------------------------

    public void TogglePanel()
    {
        if (panel.activeInHierarchy) Hide();
        else Show();
    }

    public void Show() { panel.SetActive(true); BuildUpgradeUI(); }
    public void Hide() => panel.SetActive(false);
}