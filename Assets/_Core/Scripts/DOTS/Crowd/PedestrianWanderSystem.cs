using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.AI; 
using UnityEngine;

namespace SlapGame
{
    // We removed [BurstCompile] because we use NavMesh.SamplePosition
    public partial struct PedestrianWanderSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            
            // FIX: Explicitly use Unity.Mathematics.Random
            var rng = new Unity.Mathematics.Random((uint)(SystemAPI.Time.ElapsedTime * 1000) + 1);

            foreach (var (pedState, activity, config, pathBuffer) in
                     SystemAPI.Query<RefRW<PedestrianState>, 
                                     RefRO<PedestrianActivityState>,
                                     RefRO<PedestrianConfig>, 
                                     DynamicBuffer<PedestrianPathPoint>>().WithNone<RagdollTag>())
            {
                if (activity.ValueRO.Phase != ActivityPhase.None) continue; 

                if (pedState.ValueRO.ForcedWalkTimer > 0f)
                    pedState.ValueRW.ForcedWalkTimer -= dt;

                ref var cfg = ref config.ValueRO.Value.Value;

                if (pedState.ValueRO.IsMoving)
                {
                    if (pedState.ValueRO.NeedsNewPath) continue; 
                    
                    if (pathBuffer.Length == 0 && pedState.ValueRO.ForcedWalkTimer <= 0f)
                    {
                        pedState.ValueRW.IsMoving = false;
                        PickNewIdleAction(ref pedState.ValueRW, ref cfg, ref rng);
                    }
                    else if (pathBuffer.Length == 0 && pedState.ValueRO.ForcedWalkTimer > 0f)
                    {
                        TryPickNewDestination(ref pedState.ValueRW, ref cfg, ref rng);
                    }
                }
                else
                {
                    pedState.ValueRW.StateTimer -= dt;

                    if (pedState.ValueRO.StateTimer <= 0f)
                    {
                        TryPickNewDestination(ref pedState.ValueRW, ref cfg, ref rng);
                    }
                }
            }
        }

        // FIX: Change 'Random' to 'Unity.Mathematics.Random' in the method parameters
        private void TryPickNewDestination(ref PedestrianState pedState, ref PedestrianConfigBlob cfg, ref Unity.Mathematics.Random rng)
        {
            float3 randomDir = rng.NextFloat3Direction();
            randomDir.y = 0;
            randomDir = math.normalizesafe(randomDir);
            
            float3 potentialTarget = pedState.Origin + (randomDir * rng.NextFloat(1f, cfg.WanderRadius));

            if (NavMesh.SamplePosition(potentialTarget, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
            {
                pedState.TargetPosition = hit.position;
                PickNewMoveAction(ref pedState, ref cfg, ref rng);
                
                pedState.IsMoving = true;
                pedState.NeedsNewPath = true;
            }
            else
            {
                pedState.StateTimer = 0.2f; 
            }
        }

        // FIX: Change 'Random' to 'Unity.Mathematics.Random' in the method parameters
        private void PickNewIdleAction(ref PedestrianState pedState, ref PedestrianConfigBlob cfg, ref Unity.Mathematics.Random rng)
        {
            if (cfg.IdleStates.Length == 0) return;
            
            int idleIndex = rng.NextInt(0, cfg.IdleStates.Length);
            var action = cfg.IdleStates[idleIndex];

            pedState.CurrentAnimationID = action.AnimationID;
            pedState.StateTimer = rng.NextFloat(action.MinTime, action.MaxTime);
        }

        // FIX: Change 'Random' to 'Unity.Mathematics.Random' in the method parameters
        private void PickNewMoveAction(ref PedestrianState pedState, ref PedestrianConfigBlob cfg, ref Unity.Mathematics.Random rng)
        {
            if (cfg.MovementStates.Length == 0) return;

            int moveIndex = rng.NextInt(0, cfg.MovementStates.Length);
            var action = cfg.MovementStates[moveIndex];

            pedState.CurrentAnimationID = action.AnimationID;
            pedState.CurrentMoveSpeed = action.MoveSpeed;
            pedState.CurrentTurnSpeed = action.TurnSpeed;
        }
    }
}