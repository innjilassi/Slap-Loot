// using Unity.Entities;
// using Unity.Transforms;
// using Unity.Mathematics;

// namespace SlapGame
// {
//     // Request struct
//     public struct SpawnRequest : IComponentData
//     {
//         public Entity Prefab;
//         public float3 Position;
//         public int RoomId;
//         public int ConfigIndex;
//     }

//     // Tag to hold requests
//     public struct SpawnRequestBuffer : IBufferElementData
//     {
//         public SpawnRequest Value;
//     }

//     [UpdateInGroup(typeof(InitializationSystemGroup))]
//     public partial class PedestrianSpawnSystem : SystemBase
//     {
//         protected override void OnCreate()
//         {
//             // Create a singleton entity to hold spawn requests from MonoBehaviours
//             var entity = EntityManager.CreateEntity();
//             EntityManager.AddBuffer<SpawnRequestBuffer>(entity);
//         }

//         protected override void OnUpdate()
//         {
//             var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            
//             // Get the request buffer from our singleton
//             var singleton = SystemAPI.GetSingletonEntity<SpawnRequestBuffer>();
//             var requests = EntityManager.GetBuffer<SpawnRequestBuffer>(singleton);

//             foreach (var req in requests)
//             {
//                 // Spawn the entity using the prefab
//                 Entity spawnedEntity = ecb.Instantiate(req.Value.Prefab);
                
//                 // Set position
//                 ecb.SetComponent(spawnedEntity, new LocalTransform 
//                 { 
//                     Position = req.Value.Position,
//                     Rotation = quaternion.identity,
//                     Scale = 1f
//                 });

//                 // Attach the origin component so we know where it came from when it dies
//                 ecb.AddComponent(spawnedEntity, new PedestrianOrigin 
//                 { 
//                     RoomId = req.Value.RoomId,
//                     ConfigIndex = req.Value.ConfigIndex
//                 });
//             }

//             // Clear the requests
//             requests.Clear();
            
//             ecb.Playback(EntityManager);
//             ecb.Dispose();
//         }
//     }
// }