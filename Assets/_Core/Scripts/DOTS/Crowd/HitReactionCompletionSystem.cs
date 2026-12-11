using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using UnityEngine;

namespace SlapGame
{
    [BurstCompile]
    public partial struct HitReactionCompletionSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (hitTag, pending, entity) in 
                     SystemAPI.Query<RefRW<HitReactionTag>, RefRO<PendingRagdoll>>().WithEntityAccess())
            {
                // Tick down the cached duration
                hitTag.ValueRW.Timer -= dt;

                if (hitTag.ValueRO.Timer <= 0f)
                {
                    ecb.RemoveComponent<HitReactionTag>(entity);
                    ecb.RemoveComponent<PendingRagdoll>(entity);

                    if (pending.ValueRO.ShouldDie)
                    {
                        // Enable Ragdoll by adding the tag
                        ecb.AddComponent<RagdollTag>(entity);
                        ecb.AddComponent(entity, new RagdollTimer { TimeLeft = 5f });
                        
                        // Set the ID to -1 to trigger the Empty State
                        if (state.EntityManager.HasComponent<PedestrianState>(entity))
                        {
                            var pedState = state.EntityManager.GetComponentData<PedestrianState>(entity);
                            pedState.CurrentAnimationID = -1;
                            ecb.SetComponent(entity, pedState);
                        }
                    }
                    else
                    {
                        // They survived! Go back to wandering immediately.
                        if (state.EntityManager.HasComponent<PedestrianState>(entity))
                        {
                            var pedState = state.EntityManager.GetComponentData<PedestrianState>(entity);
                            pedState.IsMoving = true;
                            pedState.NeedsNewPath = true;
                            ecb.SetComponent(entity, pedState);
                        }
                    }
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}