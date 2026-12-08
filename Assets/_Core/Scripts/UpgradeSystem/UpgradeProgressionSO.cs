using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "UpgradeProgressionData",
    menuName = "UpgradeSystem/Upgrade Progression"
)]
public class UpgradeProgressionSO : ScriptableObject
{
    public List<UpgradeDataSet> UpgradeProgression = new();
}