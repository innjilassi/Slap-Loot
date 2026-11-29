using Unity.Burst;
using Unity.Entities;
using Unity.Collections;

namespace SlapGame
{
    [BurstCompile]
    public partial struct DamageSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (health, damage, pedState, entity) in 
                     SystemAPI.Query<RefRW<Health>, RefRO<DamageRequest>, RefRW<PedestrianState>>().WithEntityAccess())
            {
                health.ValueRW.Current -= damage.ValueRO.Amount;

                if (health.ValueRO.Current <= 0)
                {
                    // If they just died, apply the ragdoll state
                    if (!SystemAPI.HasComponent<RagdollTag>(entity))
                    {
                        ecb.AddComponent<RagdollTag>(entity);
                        
                        // Start the 5-second timer
                        ecb.AddComponent(entity, new RagdollTimer { TimeLeft = 5f });
                        
                        pedState.ValueRW.CurrentAnimationID = -1;
                        pedState.ValueRW.IsMoving = false;
                        pedState.ValueRW.NeedsNewPath = false;
                    }
                }
                else
                {
                    // Means Survived the hit
                }
                if (health.ValueRO.Current > 0)
                {
                    ecb.RemoveComponent<DamageRequest>(entity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}