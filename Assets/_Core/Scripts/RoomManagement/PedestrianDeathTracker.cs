// using Unity.Entities;
// using UnityEngine;

// namespace SlapGame
// {
//     public class PedestrianDeathTracker : MonoBehaviour
//     {
//         private World _world;
//         private Entity _entity;
//         private RoomData _room;
//         private int _configIndex;
//         private PedestrianSpawner _spawner;
        
//         private bool _isCleanedUp = false;

//         public void Setup(World world, Entity entity, RoomData room, int configIndex, PedestrianSpawner spawner)
//         {
//             _world = world;
//             _entity = entity;
//             _room = room;
//             _configIndex = configIndex;
//             _spawner = spawner;
//         }

//         private void Update()
//         {
//             // Safety check for Play Mode exit
//             if (_isCleanedUp || _world == null || !_world.IsCreated)
//             {
//                 CleanupWithoutUpdatingRoom();
//                 return;
//             }

//             // Check if the entity was destroyed by DOTS
//             if (!_world.EntityManager.Exists(_entity))
//             {
//                 if (_room != null)
//                 {
//                     _room.RemovePedestrian(_configIndex);
                    
//                     // Tell the spawner to spawn a replacement immediately
//                     if (_spawner != null)
//                     {
//                         _spawner.OnPedestrianDied(_room, _configIndex);
//                     }
//                 }
                
//                 _isCleanedUp = true;
//                 Destroy(gameObject);
//             }
//         }

//         private void CleanupWithoutUpdatingRoom()
//         {
//             _isCleanedUp = true;
//             Destroy(gameObject);
//         }
//     }
// }