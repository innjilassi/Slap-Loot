using Unity.Entities;
using Unity.Collections;

namespace SlapGame
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class PedestrianDeathSystem : SystemBase
    {
        private EntityQuery _destroyQuery;
        private Entity _deathEventEntity;

        protected override void OnCreate()
        {
            // Query for entities that are about to be destroyed
            _destroyQuery = GetEntityQuery(typeof(PedestrianOrigin), typeof(Disabled)); 
            
            // We use an entity to hold death events so MonoBehaviours can read them
            _deathEventEntity = EntityManager.CreateEntity();
            EntityManager.AddBuffer<PedestrianDeathEvent>(_deathEventEntity);
        }

        protected override void OnUpdate()
        {
            var deathBuffer = EntityManager.GetBuffer<PedestrianDeathEvent>(_deathEventEntity);
            
            // Look for entities with PedestrianOrigin that are marked for destruction
            // (Assuming your slap system uses EntityManager.DestroyEntity or ECB.DestroyEntity)
            Entities
                .WithAll<PedestrianOrigin>()
                .WithNone<Disabled>() // Just an example check
                .ForEach((Entity entity, in PedestrianOrigin origin) =>
                {
                    // If your system is killing them, it probably adds a "Dead" tag before destroying.
                    // If it destroys instantly, you need to read this BEFORE destruction.
                    // Assuming you have a "Dead" component:
                    
                    // deathBuffer.Add(new PedestrianDeathEvent { 
                    //     RoomId = origin.RoomId, 
                    //     ConfigIndex = origin.ConfigIndex 
                    // });
                    
                }).WithoutBurst().Run();
        }
    }
}