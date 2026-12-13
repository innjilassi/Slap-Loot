using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace SlapGame
{
    [BurstCompile]
    public partial struct DamageSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (health, damage, pedState, config, entity) in 
                     SystemAPI.Query<RefRW<Health>, RefRO<DamageRequest>, RefRW<PedestrianState>, RefRO<PedestrianConfig>>().WithEntityAccess())
            {
                health.ValueRW.Current -= damage.ValueRO.Amount;
                
                if (SystemAPI.HasComponent<HitReactionTag>(entity)) continue;

                ref var cfg = ref config.ValueRO.Value.Value;
                int dirIndex = (int)damage.ValueRO.HitDirEnum;
                
                if (cfg.HitReactionIDs.Length > dirIndex && cfg.HitReactionIDs[dirIndex].Length > 0)
                {
                    ref var animArray = ref cfg.HitReactionIDs[dirIndex];
                    int randomIndex = UnityEngine.Random.Range(0, animArray.Length);
                    
                    // Extract the data struct
                    HitReactionData reactionData = animArray[randomIndex];

                    // 1. Set the Anim ID (int)
                    pedState.ValueRW.CurrentAnimationID = reactionData.AnimationID;
                    
                    // 2. Pause Wandering
                    pedState.ValueRW.IsMoving = false;
                    pedState.ValueRW.NeedsNewPath = false;
                    
                    // 3. Add the Tag (with the Duration) and Pending Death status
                    ecb.AddComponent(entity, new HitReactionTag { Timer = reactionData.Duration });
                    ecb.AddComponent(entity, new PendingRagdoll 
                    { 
                        ShouldDie = health.ValueRO.Current <= 0 
                    });
                    
                    // Debug.Log($"Pedestrian {entity.Index} hit! Playing Anim: {reactionData.AnimationID} for {reactionData.Duration}s");
                }

                ecb.RemoveComponent<DamageRequest>(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}