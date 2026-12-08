using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UpgradeUIItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI upgradeNameTxt;
    [SerializeField] private TextMeshProUGUI upgradeValueTxt;
    [SerializeField] private TextMeshProUGUI priceValueTxt;
    [SerializeField] private Button buyButton;

    private UpgradeUIData data;
    private Action<UpgradeUIItem> onBuyClicked;

    public UpgradeUIData Data => data;

    public void SetData(UpgradeUIData upgradeData, Action<UpgradeUIItem> onBuy)
    {
        data = upgradeData;
        onBuyClicked = onBuy;

        if (data == null) return;

        if (upgradeNameTxt != null)
            upgradeNameTxt.SetText(data.upgradeName);

        if (upgradeValueTxt != null)
        {
            // Shows: "3 → 4"  (current value → next value)
            // When maxed:  "10"
            upgradeValueTxt.SetText(data.isMaxed
                ? data.value.ToString("0.##")
                : $"{data.value:0.##} - {data.nextValue:0.##}");
        }

        if (priceValueTxt != null)
            priceValueTxt.SetText(data.isMaxed ? "MAX" : $"${data.cost}");

        if (buyButton != null)
        {
            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => onBuyClicked?.Invoke(this));
        }
    }

    public void SetAffordable(bool canAfford)
    {
        if (buyButton == null || data == null) return;
        buyButton.interactable = !data.isMaxed && canAfford;
    }
}