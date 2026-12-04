using UnityEngine;
using Unity.AI.Navigation;

namespace SlapGame
{
    public class RoomController : MonoBehaviour
    {
        [Header("Configuration")]
        public RoomData RoomInfo;

        [Header("Physical Elements")]
        public NavMeshLink DoorLink; 
        public BoxCollider SpawnZone;

        private void Start()
        {
            if (RoomInfo == null) return;

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.SubscribeToRoomUnlocks(HandleRoomUnlocked);
            }
            if(DoorLink != null && DoorLink.TryGetComponent(out Collider doorCollider))
            {
                doorCollider.enabled = false;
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
            if (DoorLink != null && RoomInfo != null)
            {
                DoorLink.activated = RoomInfo.IsCurrentlyUnlocked;
            }
        }

        public Vector3 GetRandomSpawnPoint()
        {
            if (SpawnZone == null) return transform.position;

            Bounds bounds = SpawnZone.bounds;
            return new Vector3(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                bounds.min.y, 
                UnityEngine.Random.Range(bounds.min.z, bounds.max.z)
            );
        }
    }
}