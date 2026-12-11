using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using Unity.Collections;

namespace SlapGame
{
    [BurstCompile]
    public partial struct RagdollSystem : ISystem
    {
        private Unity.Mathematics.Random _rng;

        public void OnCreate(ref SystemState state)
        {
            _rng = new Unity.Mathematics.Random(
                (uint)(System.DateTime.UtcNow.Ticks ^ 0x9E3779B9u));
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float deltaTime = SystemAPI.Time.DeltaTime;

            // --- 1. Wake up Physics, Disable Objects, & Spawn ---
            foreach (var (ragdollTag, damage, entity) in
                     SystemAPI.Query<RefRO<RagdollTag>, RefRO<DamageRequest>>().WithEntityAccess())
            {
                // --- Clear the interactable reservation ---
                if (state.EntityManager.HasComponent<PedestrianActivityState>(entity))
                {
                    var activity = state.EntityManager.GetComponentData<PedestrianActivityState>(entity);

                    if (activity.TargetInteractable != Entity.Null &&
                        state.EntityManager.HasComponent<Interactable>(activity.TargetInteractable))
                    {
                        var inter = state.EntityManager.GetComponentData<Interactable>(activity.TargetInteractable);

                        if (inter.ReservedBy == entity)
                        {
                            inter.IsOccupied = false;
                            inter.ReservedBy = Entity.Null;
                            ecb.SetComponent(activity.TargetInteractable, inter);
                        }
                    }

                    activity.Phase = ActivityPhase.None;
                    activity.TargetInteractable = Entity.Null;
                    ecb.SetComponent(entity, activity);
                }
                // ------------------------------------------------

                // --- Read the shared spawn prefab ONCE ---
                Entity sharedPrefab = Entity.Null;
                if (state.EntityManager.HasComponent<PedestrianSpawnOnDeath>(entity))
                {
                    sharedPrefab = state.EntityManager
                        .GetComponentData<PedestrianSpawnOnDeath>(entity)
                        .PrefabToSpawn;
                }

                // --- Iterate ALL disable objects ---
                if (state.EntityManager.HasBuffer<PedestrianDisablingObject>(entity))
                {
                    var disableBuffer = state.EntityManager
                        .GetBuffer<PedestrianDisablingObject>(entity, true);

                    for (int i = 0; i < disableBuffer.Length; i++)
                    {
                        Entity objToDisable = disableBuffer[i].ObjectToDisable;

                        if (objToDisable == Entity.Null || !state.EntityManager.Exists(objToDisable))
                            continue;

                        // 1. Capture world transform BEFORE destroying
                        float3 spawnPos = float3.zero;
                        quaternion spawnRot = quaternion.identity;

                        if (SystemAPI.HasComponent<LocalToWorld>(objToDisable))
                        {
                            var worldPos = SystemAPI.GetComponent<LocalToWorld>(objToDisable);
                            spawnPos = worldPos.Position;
                            spawnRot = worldPos.Rotation;
                        }

                        // 2. Recursively destroy the object and all its children
                        DestroyEntityRecursive(ref state, ecb, objToDisable);

                        // 3. Spawn the SHARED prefab at this object's position
                        if (sharedPrefab != Entity.Null)
                        {
                            Entity spawnedObj = ecb.Instantiate(sharedPrefab);

                            ecb.SetComponent(spawnedObj, new LocalTransform
                            {
                                Position = spawnPos,
                                Rotation = spawnRot,
                                Scale = 1f
                            });
                            
                            // Note: We removed the velocity launch logic here
                            // If you want the spawned object to just drop, let gravity handle it.
                        }
                    }
                }

                WakeUpPhysicsRecursive(ref state, ecb, entity);
                ecb.RemoveComponent<DamageRequest>(entity);
            }

            // --- 2. Handle the 5-second Timer and Destroy ---
            foreach (var (timer, entity) in
                     SystemAPI.Query<RefRW<RagdollTimer>>().WithEntityAccess())
            {
                timer.ValueRW.TimeLeft -= deltaTime;

                if (timer.ValueRO.TimeLeft <= 0f)
                {
                    ecb.DestroyEntity(entity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private void DestroyEntityRecursive(ref SystemState state, EntityCommandBuffer ecb, Entity entity)
        {
            if (state.EntityManager.HasBuffer<Child>(entity))
            {
                var children = state.EntityManager.GetBuffer<Child>(entity);
                foreach (var child in children)
                {
                    DestroyEntityRecursive(ref state, ecb, child.Value);
                }
            }
            ecb.DestroyEntity(entity);
        }

        // Renamed from ApplyPhysicsRecursive. Just turns the bones dynamic.
        private void WakeUpPhysicsRecursive(ref SystemState state, EntityCommandBuffer ecb, Entity currentEntity)
        {
            if (state.EntityManager.HasComponent<PhysicsVelocity>(currentEntity) &&
                state.EntityManager.HasComponent<PhysicsMass>(currentEntity))
            {
                var mass = state.EntityManager.GetComponentData<PhysicsMass>(currentEntity);

                // Only change mass so gravity takes over
                if (mass.InverseMass == 0f)
                {
                    mass.InverseMass = 1f;
                    ecb.SetComponent(currentEntity, mass);
                }
            }

            if (state.EntityManager.HasBuffer<Child>(currentEntity))
            {
                var childBuffer = state.EntityManager.GetBuffer<Child>(currentEntity);
                foreach (var child in childBuffer)
                    WakeUpPhysicsRecursive(ref state, ecb, child.Value);
            }
        }
    }
}