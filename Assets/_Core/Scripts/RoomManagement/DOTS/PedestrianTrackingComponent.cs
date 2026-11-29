using Unity.Entities;

namespace SlapGame
{
    // Attached to the pedestrian Entity
    public struct PedestrianRoomOrigin : IComponentData
    {
        public int RoomId;
        public int ConfigIndex;
    }

    // This stays on the entity even after it's "destroyed" (so we can read it before it disappears)
    public struct PedestrianCleanup : ICleanupComponentData
    {
        public int RoomId;
        public int ConfigIndex;
    }

    // The buffer to communicate with the Main Thread
    public struct RoomDeathEvent : IBufferElementData
    {
        public int RoomId;
        public int ConfigIndex;
    }

    // Used to uniquely identify which ECS prefab to spawn
    public struct PedestrianPrefabID : IComponentData
    {
        public int Value;
    }
}