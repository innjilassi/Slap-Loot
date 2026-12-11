using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace SlapGame
{
    [BurstCompile]
    public partial struct PedestrianWanderSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var rng = new Random((uint)(SystemAPI.Time.ElapsedTime * 1000) + 1);

            foreach (var (pedState, activity, config, pathBuffer) in
                     SystemAPI.Query<RefRW<PedestrianState>,
                                     RefRO<PedestrianActivityState>,
                                     RefRO<PedestrianConfig>,
                                     DynamicBuffer<PedestrianPathPoint>>().WithNone<RagdollTag>().WithNone<HitReactionTag>())
            {
                // If busy with an activity, skip
                if (activity.ValueRO.Phase != ActivityPhase.None) continue;

                // Tick down the forced walk timer
                if (pedState.ValueRO.ForcedWalkTimer > 0f)
                {
                    pedState.ValueRW.ForcedWalkTimer -= dt;
                }

                ref var cfg = ref config.ValueRO.Value.Value;

                if (pedState.ValueRO.IsMoving)
                {
                    // Waiting on bridge system to resolve a new path
                    if (pedState.ValueRO.NeedsNewPath) continue;

                    // Reached the destination
                    if (pathBuffer.Length == 0)
                    {
                        if (pedState.ValueRO.ForcedWalkTimer <= 0f)
                        {
                            pedState.ValueRW.IsMoving = false;
                            PickNewIdleAction(ref pedState.ValueRW, ref cfg, ref rng);
                        }
                        else
                        {
                            // Forced to keep walking — request a new target+path.
                            pedState.ValueRW.NeedsNewPath = true;
                        }
                    }
                }
                else
                {
                    pedState.ValueRW.StateTimer -= dt;

                    if (pedState.ValueRO.StateTimer <= 0f)
                    {
                        PickNewMoveAction(ref pedState.ValueRW, ref cfg, ref rng);

                        pedState.ValueRW.IsMoving = true;
                        pedState.ValueRW.NeedsNewPath = true;
                        // TargetPosition picked + validated by NavMeshBridgeSystem
                    }
                }
            }
        }

        private void PickNewIdleAction(ref PedestrianState pedState, ref PedestrianConfigBlob cfg, ref Random rng)
        {
            if (cfg.IdleStates.Length == 0) return;

            int idleIndex = rng.NextInt(0, cfg.IdleStates.Length);
            var action = cfg.IdleStates[idleIndex];

            pedState.CurrentAnimationID = action.AnimationID;
            pedState.StateTimer = rng.NextFloat(action.MinTime, action.MaxTime);
        }

        private void PickNewMoveAction(ref PedestrianState pedState, ref PedestrianConfigBlob cfg, ref Random rng)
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