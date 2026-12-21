using UnityEngine;
using Unity.AI.Navigation;
using System.Collections.Generic;

namespace SlapGame
{
    public class RoomController : MonoBehaviour
    {
        [Header("Configuration")]
        public RoomData RoomInfo;

        [Header("Physical Elements")]
        public BoxCollider SpawnZone; // legacy single-zone (kept for backward compat)

        [Header("Door Links")]
        [Tooltip("All NavMeshLinks that serve as doors for this room.\n" +
                 "Each link's collider is disabled when the room unlocks.")]
        public List<NavMeshLink> DoorLinks = new List<NavMeshLink>();

        [Header("Spawn Zones (preferred)")]
        [Tooltip("If any entries here are non-null, they take priority over SpawnZone.\n" +
                 "Zones are picked weighted by their world-space footprint area (XZ).")]
        public List<BoxCollider> SpawnZones = new List<BoxCollider>();

        private void Start()
        {
            if (RoomInfo == null) return;

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.SubscribeToRoomUnlocks(HandleRoomUnlocked);
            }
        }

        private void OnDestroy()
        {
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.UnsubscribeFromRoomUnlocks(HandleRoomUnlocked);
            }
        }

        private void HandleRoomUnlocked(RoomData unlockedRoom)
        {
            if (unlockedRoom == RoomInfo)
            {
                UpdateDoorState();
            }
        }

        private void UpdateDoorState()
        {
            if (RoomInfo == null) return;

            bool unlocked = RoomInfo.IsCurrentlyUnlocked;

            if (DoorLinks == null) return;

            for (int i = 0; i < DoorLinks.Count; i++)
            {
                var link = DoorLinks[i];
                if (link == null) continue;

                link.activated = unlocked;

                // Disable the link's collider (typically the blocking volume)
                if (link.TryGetComponent(out Collider doorCollider))
                {
                    doorCollider.isTrigger = unlocked; // trigger when unlocked, solid when locked    
                }
            }
        }

        /// <summary>
        /// Returns a random point inside a spawn zone, weighted by each zone's
        /// world-space footprint area (bounds.size.x * bounds.size.z).
        /// Falls back to the legacy SpawnZone, then to the room's transform.
        /// </summary>
        public Vector3 GetRandomSpawnPoint()
        {
            // 1. Prefer the list of zones (area-weighted)
            var zone = PickRandomZoneWeighted(SpawnZones);
            if (zone != null)
                return RandomPointInBox(zone);

            // 2. Fall back to the legacy single zone
            if (SpawnZone != null)
                return RandomPointInBox(SpawnZone);

            // 3. Last resort
            return transform.position;
        }

        /// <summary>
        /// Picks a random active/enabled BoxCollider weighted by footprint area.
        /// Returns null if the list is empty or has no valid entries.
        /// </summary>
        private static BoxCollider PickRandomZoneWeighted(List<BoxCollider> zones)
        {
            if (zones == null || zones.Count == 0) return null;

            // 1. Sum footprint areas of valid entries
            float totalArea = 0f;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || !z.enabled || !z.gameObject.activeInHierarchy) continue;
                totalArea += FootprintArea(z);
            }
            if (totalArea <= 0f) return null;

            // 2. Roll in [0, totalArea)
            float roll = UnityEngine.Random.value * totalArea;

            // 3. Walk entries, subtracting each zone's area until the roll lands
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || !z.enabled || !z.gameObject.activeInHierarchy) continue;

                float area = FootprintArea(z);
                if (roll < area) return z;
                roll -= area;
            }

            // Floating-point edge case: return the last valid zone
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (z != null && z.enabled && z.gameObject.activeInHierarchy) return z;
            }
            return null;
        }

        /// <summary>
        /// World-space footprint area of the collider (XZ plane).
        /// Uses Bounds so rotation/scale are respected.
        /// </summary>
        private static float FootprintArea(BoxCollider box)
        {
            Vector3 s = box.bounds.size;
            return s.x * s.z;
        }

        /// <summary>
        /// Uniform random point inside the world-space AABB of the collider.
        /// </summary>
        private static Vector3 RandomPointInBox(BoxCollider box)
        {
            Bounds b = box.bounds;
            return new Vector3(
                UnityEngine.Random.Range(b.min.x, b.max.x),
                b.min.y, // ground-level as before
                UnityEngine.Random.Range(b.min.z, b.max.z)
            );
        }
    }
}