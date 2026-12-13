using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using UnityEngine.AI;
using UnityEngine;

namespace SlapGame
{
    [UpdateBefore(typeof(PedestrianWanderSystem))]
    public partial class PedestrianActivitySystem : SystemBase
    {
        private EntityQuery interactableQuery;

        protected override void OnCreate()
        {
            interactableQuery = GetEntityQuery(typeof(Interactable));
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            
            var interactables = interactableQuery.ToEntityArray(Allocator.TempJob);
            var interactableData = interactableQuery.ToComponentDataArray<Interactable>(Allocator.TempJob);

            // --- PHASE 1: SEARCH & RESERVE ---
            // ADDED: .WithNone<RagdollTag>() so they stop searching for chairs if they are dead
            foreach (var (activity, pedState, config, transform, pathBuffer, entity) in
                     SystemAPI.Query<RefRW<PedestrianActivityState>, RefRW<PedestrianState>, RefRO<PedestrianConfig>, RefRO<LocalTransform>, DynamicBuffer<PedestrianPathPoint>>()
                             .WithNone<RagdollTag>().WithNone<HitReactionTag>()
                             .WithEntityAccess())
            {
                ref var cfg = ref config.ValueRO.Value.Value;

                if (activity.ValueRO.CooldownTimer > 0f)
                    activity.ValueRW.CooldownTimer -= dt;

                if (activity.ValueRO.Phase == ActivityPhase.None && 
                    !pedState.ValueRO.IsMoving && 
                    activity.ValueRO.CooldownTimer <= 0f) 
                {
                    if (UnityEngine.Random.Range(0f, 1f) < cfg.ActivitySearchChance)
                    {
                        float3 pedPos = transform.ValueRO.Position;
                        float searchRadiusSq = 30f * 30f; 
                        
                        Entity bestInteractable = Entity.Null;
                        Interactable bestInteractableData = default;
                        float closestDistanceSq = float.MaxValue;

                        for (int i = 0; i < interactables.Length; i++)
                        {
                            if (interactableData[i].IsOccupied || interactableData[i].ReservedBy != Entity.Null) continue;

                            float distSq = math.distancesq(pedPos, interactableData[i].TargetPosition);
                            
                            if (distSq < searchRadiusSq && distSq < closestDistanceSq)
                            {
                                closestDistanceSq = distSq;
                                bestInteractable = interactables[i];
                                bestInteractableData = interactableData[i];
                            }
                        }

                        if (bestInteractable != Entity.Null)
                        {
                            var path = new NavMeshPath();
                            if (NavMesh.CalculatePath(pedPos, bestInteractableData.TargetPosition, NavMesh.AllAreas, path))
                            {
                                if (path.status == NavMeshPathStatus.PathComplete && path.corners.Length > 1)
                                {
                                    float3 finalCorner = path.corners[path.corners.Length - 1];
                                    float distanceToChair = math.distance(finalCorner, bestInteractableData.TargetPosition);

                                    if (distanceToChair < 2.0f) 
                                    {
                                        activity.ValueRW.Phase = ActivityPhase.MovingToInteractable;
                                        activity.ValueRW.TargetInteractable = bestInteractable;
                                        activity.ValueRW.TargetPos = bestInteractableData.TargetPosition;
                                        activity.ValueRW.TargetRot = bestInteractableData.TargetForward;
                                        
                                        if (SystemAPI.HasBuffer<InteractableAnimation>(bestInteractable))
                                        {
                                            var animBuffer = SystemAPI.GetBuffer<InteractableAnimation>(bestInteractable);
                                            if (animBuffer.Length > 0)
                                            {
                                                int randomIndex = UnityEngine.Random.Range(0, animBuffer.Length);
                                                activity.ValueRW.TargetAnimationID = animBuffer[randomIndex].AnimationID;
                                            }
                                            else activity.ValueRW.TargetAnimationID = 0; 
                                        }
                                        else activity.ValueRW.TargetAnimationID = 0; 
                                        
                                        pedState.ValueRW.IsMoving = true;
                                        pedState.ValueRW.NeedsNewPath = false;

                                        if (cfg.MovementStates.Length > 0)
                                        {
                                            int randomMoveIndex = UnityEngine.Random.Range(0, cfg.MovementStates.Length);
                                            var moveAction = cfg.MovementStates[randomMoveIndex]; 
                                            
                                            pedState.ValueRW.CurrentAnimationID = moveAction.AnimationID;
                                            pedState.ValueRW.CurrentMoveSpeed = moveAction.MoveSpeed;
                                            pedState.ValueRW.CurrentTurnSpeed = moveAction.TurnSpeed;
                                        }

                                        pathBuffer.Clear();
                                        for (int j = 1; j < path.corners.Length; j++)
                                            pathBuffer.Add(new PedestrianPathPoint { Value = path.corners[j] });

                                        var inter = bestInteractableData;
                                        inter.ReservedBy = entity; 
                                        ecb.SetComponent(bestInteractable, inter);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // --- PHASE 2: MOVEMENT, ALIGNMENT & USING ---
            // ADDED: .WithNone<RagdollTag>() so they stop moving/aligning if they get slapped
            foreach (var (activity, pedState, config, transform, pathBuffer, entity) in
                     SystemAPI.Query<RefRW<PedestrianActivityState>, RefRW<PedestrianState>, RefRO<PedestrianConfig>, RefRW<LocalTransform>, DynamicBuffer<PedestrianPathPoint>>()
                             .WithNone<RagdollTag>()
                             .WithEntityAccess())
            {
                ref var cfg = ref config.ValueRO.Value.Value;
                
                if (activity.ValueRO.Phase == ActivityPhase.MovingToInteractable)
                {
                    if (pathBuffer.Length == 0)
                    {
                        activity.ValueRW.Phase = ActivityPhase.AligningToTarget;
                    }
                }
                else if (activity.ValueRO.Phase == ActivityPhase.AligningToTarget)
                {
                    float3 targetDir = math.normalize(activity.ValueRO.TargetRot);
                    quaternion targetRotation = quaternion.LookRotationSafe(targetDir, math.up());
                    
                    transform.ValueRW.Rotation = math.slerp(
                        transform.ValueRO.Rotation, 
                        targetRotation, 
                        math.saturate(dt * 5f));

                    transform.ValueRW.Position = math.lerp(
                        transform.ValueRO.Position, 
                        activity.ValueRO.TargetPos, 
                        math.saturate(dt * 5f));

                    float distToTarget = math.distance(transform.ValueRO.Position, activity.ValueRO.TargetPos);

                    if (math.dot(transform.ValueRO.Forward(), targetDir) > 0.99f && distToTarget < 0.1f)
                    {
                        transform.ValueRW.Position = activity.ValueRO.TargetPos;

                        activity.ValueRW.Phase = ActivityPhase.UsingInteractable;
                        
                        if (SystemAPI.HasComponent<Interactable>(activity.ValueRO.TargetInteractable))
                        {
                            var inter = SystemAPI.GetComponent<Interactable>(activity.ValueRO.TargetInteractable);
                            activity.ValueRW.Timer = UnityEngine.Random.Range(inter.MinTime, inter.MaxTime);
                            
                            inter.IsOccupied = true;
                            SystemAPI.SetComponent(activity.ValueRO.TargetInteractable, inter);
                        }
                        else
                        {
                            activity.ValueRW.Timer = 5f;
                        }

                        pedState.ValueRW.CurrentAnimationID = activity.ValueRO.TargetAnimationID;
                    }
                }
                else if (activity.ValueRO.Phase == ActivityPhase.UsingInteractable)
                {
                    transform.ValueRW.Position = activity.ValueRO.TargetPos;
                    
                    activity.ValueRW.Timer -= dt;
                    if (activity.ValueRO.Timer <= 0f)
                    {
                        if (SystemAPI.HasComponent<Interactable>(activity.ValueRO.TargetInteractable))
                        {
                            var inter = SystemAPI.GetComponent<Interactable>(activity.ValueRO.TargetInteractable);
                            inter.IsOccupied = false;
                            inter.ReservedBy = Entity.Null; 
                            ecb.SetComponent(activity.ValueRO.TargetInteractable, inter);
                        }
                        
                        activity.ValueRW.Phase = ActivityPhase.None;
                        activity.ValueRW.TargetInteractable = Entity.Null;
                        
                        activity.ValueRW.CooldownTimer = UnityEngine.Random.Range(cfg.MinActivityCooldown, cfg.MaxActivityCooldown); 
                        
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(transform.ValueRO.Position, out hit, 2.0f, NavMesh.AllAreas))
                        {
                            var pos = transform.ValueRO.Position;
                            pos.y = hit.position.y;
                            transform.ValueRW.Position = pos;
                        }
                        else
                        {
                            var pos = transform.ValueRO.Position;
                            pos.y = pedState.ValueRO.Origin.y;
                            transform.ValueRW.Position = pos;
                        }

                        pedState.ValueRW.ForcedWalkTimer = UnityEngine.Random.Range(5f, 10f); 
                        pedState.ValueRW.IsMoving = true;
                        pedState.ValueRW.NeedsNewPath = true;
                        pedState.ValueRW.StateTimer = 0f;

                        if (cfg.MovementStates.Length > 0)
                        {
                            int randomMoveIndex = UnityEngine.Random.Range(0, cfg.MovementStates.Length);
                            var moveAction = cfg.MovementStates[randomMoveIndex]; 
                            
                            pedState.ValueRW.CurrentAnimationID = moveAction.AnimationID;
                            pedState.ValueRW.CurrentMoveSpeed = moveAction.MoveSpeed;
                            pedState.ValueRW.CurrentTurnSpeed = moveAction.TurnSpeed;
                        }
                    }
                }
            }

            interactables.Dispose();
            interactableData.Dispose();
            ecb.Playback(EntityManager);
            ecb.Dispose();
        }
    }
}