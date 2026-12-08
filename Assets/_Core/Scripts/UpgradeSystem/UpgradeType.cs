using System;
using System.Collections.Generic;

public enum UpgradeType
{
    RunningSpeed,
    SlapRange,
    SlapPower,
    Runtime,
    VacuumRange,
    EyeballCapacity
}

[Serializable]
public class UpgradeLevel
{
    public float Value;
    public int Cost;
}

[Serializable]
public class UpgradeDataSet
{
    public UpgradeType UpgradeType;
    public List<UpgradeLevel> Levels;
}