using UnityEngine;
using Unity.Entities;
using Unity.Transforms;

namespace SlapGame
{
    public class PedestrianSpawnerAuthoring : MonoBehaviour
    {
        [Tooltip("Add all pedestrian prefab variants here. The array index is the PrefabID.")]
        public GameObject[] PedestrianPrefabs;
    }

    public class PedestrianSpawnerBaker : Baker<PedestrianSpawnerAuthoring>
    {
        public override void Bake(PedestrianSpawnerAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            var buffer = AddBuffer<PedestrianPrefabBuffer>(entity);
            
            foreach (var prefab in authoring.PedestrianPrefabs)
            {
                if (prefab != null)
                {
                    buffer.Add(new PedestrianPrefabBuffer 
                    { 
                        Prefab = GetEntity(prefab, TransformUsageFlags.Dynamic) 
                    });
                }
                else
                {
                    // Add a null entity to keep the indices aligned
                    buffer.Add(new PedestrianPrefabBuffer { Prefab = Entity.Null });
                }
            }
        }
    }

    // --- THIS IS THE MISSING STRUCT ---
    public struct PedestrianPrefabBuffer : IBufferElementData
    {
        public Entity Prefab;
    }
}