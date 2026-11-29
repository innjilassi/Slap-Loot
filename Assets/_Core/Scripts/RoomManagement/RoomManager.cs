using UnityEngine;
using System.Collections.Generic;

namespace SlapGame
{
    public class RoomManager : MonoBehaviour
    {
        public static RoomManager Instance { get; private set; }

        [Tooltip("Add all RoomData assets here")]
        public List<RoomData> AllRoomsData = new List<RoomData>();

        public delegate void RoomUnlockedHandler(RoomData room);
        public event RoomUnlockedHandler OnRoomUnlocked;

    #if UNITY_EDITOR
        public int EditorRoomIdToUnlock = -1;

        [ContextMenu("Unlock Room in Editor")]
        public void UnlockRoomInEditor()
        {
            if (EditorRoomIdToUnlock >= 0)
            {
                UnlockRoom(EditorRoomIdToUnlock);
                EditorRoomIdToUnlock = -1;
            }
        }
    #endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            foreach (var room in AllRoomsData)
            {
                if (room != null)
                {
                    room.ResetRuntimeState();
                }
            }
        }

        public void SubscribeToRoomUnlocks(RoomUnlockedHandler callback)
        {
            foreach (var room in AllRoomsData)
            {
                if (room != null && room.IsCurrentlyUnlocked)
                {
                    callback.Invoke(room);
                }
            }
            OnRoomUnlocked += callback;
        }

        public void UnsubscribeFromRoomUnlocks(RoomUnlockedHandler callback)
        {
            OnRoomUnlocked -= callback;
        }

        public void UnlockRoom(int roomId)
        {
            var room = AllRoomsData.Find(r => r.RoomId == roomId);
            if (room != null && !room.IsCurrentlyUnlocked)
            {
                room.IsCurrentlyUnlocked = true;
                Debug.Log($"[RoomManager] Unlocked: {room.RoomName}");
                
                OnRoomUnlocked?.Invoke(room);
            }
        }
    }
}