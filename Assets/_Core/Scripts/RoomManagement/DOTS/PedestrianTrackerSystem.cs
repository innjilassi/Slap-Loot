using Unity.Entities;
using Unity.Collections;

namespace SlapGame
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class PedestrianTrackerSystem : SystemBase
    {
        private Entity _eventEntity;
        private EntityQuery _cleanupQuery;

        protected override void OnCreate()
        {
            _eventEntity = EntityManager.CreateEntity();
            EntityManager.AddBuffer<RoomDeathEvent>(_eventEntity);

            // ONLY query entities that have Cleanup but DO NOT have the Origin (meaning they are truly dead)
            _cleanupQuery = GetEntityQuery(
                ComponentType.ReadOnly<PedestrianCleanup>(),
                ComponentType.Exclude<PedestrianRoomOrigin>()
            );
        }

        protected override void OnUpdate()
        {
            if (_cleanupQuery.IsEmpty) return;

            var ecb = new EntityCommandBuffer(Allocator.Temp);
            var deathBuffer = SystemAPI.GetSingletonBuffer<RoomDeathEvent>();
            var cleanupEntities = _cleanupQuery.ToEntityArray(Allocator.Temp);

            foreach (var entity in cleanupEntities)
            {
                var cleanupData = EntityManager.GetComponentData<PedestrianCleanup>(entity);
                
                deathBuffer.Add(new RoomDeathEvent
                {
                    RoomId = cleanupData.RoomId,
                    ConfigIndex = cleanupData.ConfigIndex
                });

                ecb.RemoveComponent<PedestrianCleanup>(entity);
            }
            
            cleanupEntities.Dispose();
            ecb.Playback(EntityManager);
            ecb.Dispose();
        }
    }
}