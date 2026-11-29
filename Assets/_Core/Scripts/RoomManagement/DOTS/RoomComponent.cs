using Unity.Entities;
using UnityEngine;

namespace SlapGame
{
    // Attached to the entity when spawned
    public struct PedestrianOrigin : IComponentData
    {
        public int RoomId;       // An ID matching our RoomData
        public int ConfigIndex;  // Which pedestrian type it is
    }

    // Used to communicate deaths back to MonoBehaviour
    public struct PedestrianDeathEvent : IBufferElementData
    {
        public int RoomId;
        public int ConfigIndex;
    }
     // The Blob struct that holds the mapping
    public struct PedestrianPrefabMapping
    {
        public int PrefabID;
        public Entity PrefabEntity;
    }

    // The component attached to the Spawner that holds the Blob Asset
    public struct PedestrianPrefabMapBlob : IComponentData
    {
        public BlobAssetReference<BlobArray<PedestrianPrefabMapping>> Map;
    }
}