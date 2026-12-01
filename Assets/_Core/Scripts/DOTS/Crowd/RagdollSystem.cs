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
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float deltaTime = SystemAPI.Time.DeltaTime;

            // --- 1. Apply Physics Force, Destroy Child, & Spawn Object ---
            foreach (var (ragdollTag, damage, entity) in 
                     SystemAPI.Query<RefRO<RagdollTag>, RefRO<DamageRequest>>().WithEntityAccess())
            {
                // --- NEW: CLEAR THE INTERACTABLE RESERVATION ---
                if (state.EntityManager.HasComponent<PedestrianActivityState>(entity))
                {
                    var activity = state.EntityManager.GetComponentData<PedestrianActivityState>(entity);
                    
                    if (activity.TargetInteractable != Entity.Null && 
                        state.EntityManager.HasComponent<Interactable>(activity.TargetInteractable))
                    {
                        var inter = state.EntityManager.GetComponentData<Interactable>(activity.TargetInteractable);
                        
                        // Only free it if WE were the ones who reserved it
                        if (inter.ReservedBy == entity)
                        {
                            inter.IsOccupied = false;
                            inter.ReservedBy = Entity.Null;
                            ecb.SetComponent(activity.TargetInteractable, inter);
                        }
                    }
                    
                    // Reset their activity state so they don't hold onto the reference
                    activity.Phase = ActivityPhase.None;
                    activity.TargetInteractable = Entity.Null;
                    ecb.SetComponent(entity, activity);
                }
                // ------------------------------------------------

                if (SystemAPI.HasComponent<PedestrianSeparatingObject>(entity))
                {
                    var separationData = SystemAPI.GetComponent<PedestrianSeparatingObject>(entity);
                    Entity objToSeparate = separationData.ObjectToSeparate;

                    if (objToSeparate != Entity.Null && state.EntityManager.Exists(objToSeparate))
                    {
                        // 1. Get the exact world position of the child object
                        float3 spawnPos = float3.zero;
                        quaternion spawnRot = quaternion.identity;

                        if (SystemAPI.HasComponent<LocalToWorld>(objToSeparate))
                        {
                            var worldPos = SystemAPI.GetComponent<LocalToWorld>(objToSeparate);
                            spawnPos = worldPos.Position;
                            spawnRot = worldPos.Rotation;
                        }

                        // 2. Recursively destroy the object and all its children
                        DestroyEntityRecursive(ref state, ecb, objToSeparate);

                        // 3. Spawn the new object at the exact same position
                        if (SystemAPI.HasComponent<PedestrianSpawnOnDeath>(entity))
                        {
                            var spawnData = SystemAPI.GetComponent<PedestrianSpawnOnDeath>(entity);
                            if (spawnData.PrefabToSpawn != Entity.Null)
                            {
                                Entity spawnedObj = ecb.Instantiate(spawnData.PrefabToSpawn);
                                
                                ecb.SetComponent(spawnedObj, new LocalTransform
                                {
                                    Position = spawnPos,
                                    Rotation = spawnRot,
                                    Scale = 1f
                                });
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