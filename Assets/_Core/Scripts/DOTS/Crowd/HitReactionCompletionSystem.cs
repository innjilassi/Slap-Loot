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

            foreach (var (hitTag, pending, pedState, config, entity) in 
                     SystemAPI.Query<RefRW<HitReactionTag>, RefRO<PendingRagdoll>, RefRW<PedestrianState>, RefRO<PedestrianConfig>>().WithEntityAccess())
            {
                if (pending.ValueRO.ShouldDie)
                {
                    // Full Duration (Normal speed)
                    hitTag.ValueRW.Timer -= dt;
                }
                else
                {
                    // 30% of the Duration (3.33x faster)
                    // Divide dt by 0.3f to drain the timer faster
                    hitTag.ValueRW.Timer -= dt / 0.5f; 
                }

                if (hitTag.ValueRO.Timer <= 0f)
                {
                    ecb.RemoveComponent<HitReactionTag>(entity);
                    ecb.RemoveComponent<PendingRagdoll>(entity);

                    if (pending.ValueRO.ShouldDie)
                    {
                        // Enable Ragdoll
                        ecb.AddComponent<RagdollTag>(entity);
                        ecb.AddComponent(entity, new RagdollTimer { TimeLeft = 5f });
                        
                        pedState.ValueRW.CurrentAnimationID = -1;
                    }
                    else
                    {
                        // They survived! 
                        ref var cfg = ref config.ValueRO.Value.Value;
                        
                        if (cfg.MovementStates.Length > 0)
                        {
                            int randomMoveIndex = UnityEngine.Random.Range(0, cfg.MovementStates.Length);
                            var moveAction = cfg.MovementStates[randomMoveIndex]; 
                            
                            pedState.ValueRW.CurrentAnimationID = moveAction.AnimationID;
                            pedState.ValueRW.CurrentMoveSpeed = moveAction.MoveSpeed;
                            pedState.ValueRW.CurrentTurnSpeed = moveAction.TurnSpeed;
                        }
                        else if (cfg.IdleStates.Length > 0)
                        {
                            int randomIdleIndex = UnityEngine.Random.Range(0, cfg.IdleStates.Length);
                            var idleAction = cfg.IdleStates[randomIdleIndex]; 
                            
                            pedState.ValueRW.CurrentAnimationID = idleAction.AnimationID;
                        }

                        pedState.ValueRW.IsMoving = true;
                        pedState.ValueRW.NeedsNewPath = true;
                        pedState.ValueRW.StateTimer = 0f;
                    }
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}