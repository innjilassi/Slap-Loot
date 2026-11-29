using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace SlapGame
{
    [System.Serializable]
    public struct PedestrianSpawnConfig
    {
        [Tooltip("Must match the PrefabID in PedestrianSpawnerAuthoring.")]
        public int PrefabID; 
        public int MaxCount;
        [System.NonSerialized] public int CurrentCount;
    }

    [CreateAssetMenu(fileName = "New Room Data", menuName = "SlapGame/Room Data")]
    public class RoomData : ScriptableObject
    {
        [Header("Room Identity")]
        public string RoomName = "Room 1";
        public int RoomId; 

        [Header("Pedestrian Configurations")]
        public List<PedestrianSpawnConfig> PedestrianConfigs = new List<PedestrianSpawnConfig>();

        [Header("State")]
        public bool IsUnlockedByDefault = false;
        [System.NonSerialized] public bool IsCurrentlyUnlocked;
        
        public bool HasAnySpace
        {
            get
            {
                foreach (var config in PedestrianConfigs)
                    if (config.CurrentCount < config.MaxCount) return true;
                return false;
            }
        }

        public void ResetRuntimeState()
        {
            IsCurrentlyUnlocked = IsUnlockedByDefault;
            for (int i = 0; i < PedestrianConfigs.Count; i++)
            {
                var config = PedestrianConfigs[i];
                config.CurrentCount = 0;
                PedestrianConfigs[i] = config;
            }
        }

    public void AddPedestrian(int configIndex)
    {
        if (configIndex >= 0 && configIndex < PedestrianConfigs.Count)
        {
            var config = PedestrianConfigs[configIndex];
            if (config.CurrentCount < config.MaxCount)
            {
                config.CurrentCount++;
                PedestrianConfigs[configIndex] = config; 
            }
        }
    }

        public void RemovePedestrian(int configIndex)
        {
            if (configIndex >= 0 && configIndex < PedestrianConfigs.Count)
            {
                var config = PedestrianConfigs[configIndex];
                if (config.CurrentCount > 0)
                {
                    config.CurrentCount--;
                    PedestrianConfigs[configIndex] = config;
                }
            }
        }
    }
}