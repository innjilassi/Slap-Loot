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

            // --- 1. Apply Physics Force, Disable Objects, & Spawn ---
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

                            // 4. Add forward velocity if the spawned object has a rigid body
                            if (state.EntityManager.HasComponent<PhysicsVelocity>(sharedPrefab))
                            {
                                // Randomized launch direction:
                                //   Z fixed at 0.5, X & Y random in [-1, 1], then normalized
                                float rx = _rng.NextFloat(-1f, 1f);
                                float ry = _rng.NextFloat(-1f, 1f);
                                float3 dir = math.normalize(new float3(rx, ry, 0.5f));

                                float3 forward = math.mul(spawnRot, dir);
                                float3 initialLinear = forward * damage.ValueRO.Force * 0.1f;

                                var velocity = new PhysicsVelocity
                                {
                                    Linear = initialLinear,
                                    Angular = float3.zero
                                };

                                // If the prefab already has an authored PhysicsVelocity, add to it
                                var prefabVel = state.EntityManager
                                    .GetComponentData<PhysicsVelocity>(sharedPrefab);
                                velocity.Linear += prefabVel.Linear;
                                velocity.Angular += prefabVel.Angular;

                                ecb.SetComponent(spawnedObj, velocity);
                            }
                        }
                    }
                }

                ApplyPhysicsRecursive(ref state, ecb, entity, damage.ValueRO);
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

        private void ApplyPhysicsRecursive(ref SystemState state, EntityCommandBuffer ecb, Entity currentEntity, DamageRequest damage)
        {
            if (state.EntityManager.HasComponent<PhysicsVelocity>(currentEntity) &&
                state.EntityManager.HasComponent<PhysicsMass>(currentEntity))
            {
                var mass = state.EntityManager.GetComponentData<PhysicsMass>(currentEntity);

                if (mass.InverseMass == 0f)
                {
                    mass.InverseMass = 1f;
                    ecb.SetComponent(currentEntity, mass);
                }

                var velocity = state.EntityManager.GetComponentData<PhysicsVelocity>(currentEntity);
                var boneTransform = state.EntityManager.GetComponentData<LocalTransform>(currentEntity);

                float3 boneDir = boneTransform.Position - damage.HitPosition;
                float3 forceDir;

                if (math.lengthsq(boneDir) > 0.01f)
                    forceDir = math.normalize(boneDir);
                else
                    forceDir = damage.HitDirection;

                float massScale = math.max(1f, mass.InverseMass);
                velocity.Linear += (forceDir * damage.Force) / massScale;
                velocity.Angular += damage.HitDirection * damage.Force * 0.5f;
                velocity.Linear += new float3(0, damage.Force * 0.2f, 0);

                ecb.SetComponent(currentEntity, velocity);
            }

            if (state.EntityManager.HasBuffer<Child>(currentEntity))
            {
                var childBuffer = state.EntityManager.GetBuffer<Child>(currentEntity);
                foreach (var child in childBuffer)
                    ApplyPhysicsRecursive(ref state, ecb, child.Value, damage);
            }
        }
    }
}