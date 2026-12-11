using Unity.Entities;
using UnityEngine;
using Unity.Mathematics;
using System.Collections.Generic;

namespace SlapGame
{
    // Single shared spawn prefab
    public struct PedestrianSpawnOnDeath : IComponentData
    {
        public Entity PrefabToSpawn;
    }

    // Buffer of objects to disable
    public struct PedestrianDisablingObject : IBufferElementData
    {
        public Entity ObjectToDisable;
    }

    public class PedestrianAuthoring : MonoBehaviour
    {
        public float WanderRadius = 10f;
        public float MaxHealth = 100f;

        [Header("Disable Objects")]
        public List<GameObject> ObjectsToDisable = new List<GameObject>();

        [Header("Spawn")]
        public GameObject PrefabToSpawnOnDeath;

        [Header("Activity Settings")]
        [Range(0f, 1f)] public float ActivitySearchChance = 0.05f;
        public float MinActivityCooldown = 10f;
        public float MaxActivityCooldown = 20f;

        [System.Serializable]
        public struct IdleAction
        {
            public string Name;
            public int AnimationID;
            public float MinTime;
            public float MaxTime;
            public bool LockMovement;
        }

        [System.Serializable]
        public struct MoveAction
        {
            public string Name;
            public int AnimationID;
            public float MoveSpeed;
            public float TurnSpeed;
        }

        [System.Serializable]
        public struct HitReactionAnim
        {
            public int AnimationID;
            public float Duration; // Cache the duration in editor
        }

        [System.Serializable]
        public struct HitReactionAction
        {
            public HitDirection Direction;
            public HitReactionAnim[] Reactions; // List of IDs + Durations
        }

        [Header("Idle Actions")]
        public IdleAction[] IdleStates;

        [Header("Movement Actions")]
        public MoveAction[] MovementStates;

        [Header("Hit Reactions (Per Direction)")]
        public HitReactionAction[] HitReactions;
    }

    public class PedestrianBaker : Baker<PedestrianAuthoring>
    {
        public override void Bake(PedestrianAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            // --- Blob config ---
            var builder = new BlobBuilder(Unity.Collections.Allocator.Temp);
            ref var root = ref builder.ConstructRoot<PedestrianConfigBlob>();

            root.WanderRadius = authoring.WanderRadius;
            root.ActivitySearchChance = authoring.ActivitySearchChance;
            root.MinActivityCooldown = authoring.MinActivityCooldown;
            root.MaxActivityCooldown = authoring.MaxActivityCooldown;

            var idleArray = builder.Allocate(ref root.IdleStates, authoring.IdleStates.Length);
            for (int i = 0; i < idleArray.Length; i++)
            {
                idleArray[i] = new IdleStateData
                {
                    AnimationID = authoring.IdleStates[i].AnimationID,
                    MinTime = authoring.IdleStates[i].MinTime,
                    MaxTime = authoring.IdleStates[i].MaxTime,
                    LockMovement = authoring.IdleStates[i].LockMovement
                };
            }

            var moveArray = builder.Allocate(ref root.MovementStates, authoring.MovementStates.Length);
            for (int i = 0; i < moveArray.Length; i++)
            {
                moveArray[i] = new MovementStateData
                {
                    AnimationID = authoring.MovementStates[i].AnimationID,
                    MoveSpeed = authoring.MovementStates[i].MoveSpeed,
                    TurnSpeed = authoring.MovementStates[i].TurnSpeed
                };
            }

            // --- Bake Hit Reactions ---
            var hitReactArray = builder.Allocate(ref root.HitReactionIDs, 6);
            
            // Initialize with empty arrays
            for (int i = 0; i < 6; i++)
            {
                builder.Allocate(ref hitReactArray[i], 0);
            }

            if (authoring.HitReactions != null)
            {
                foreach (var reaction in authoring.HitReactions)
                {
                    int dirIndex = (int)reaction.Direction;
                    
                    if (reaction.Reactions != null && reaction.Reactions.Length > 0)
                    {
                        var animArray = builder.Allocate(ref hitReactArray[dirIndex], reaction.Reactions.Length);
                        for (int i = 0; i < animArray.Length; i++)
                        {
                            // Store both ID and Duration into the blob
                            animArray[i] = new HitReactionData
                            {
                                AnimationID = reaction.Reactions[i].AnimationID,
                                Duration = reaction.Reactions[i].Duration
                            };
                        }
                    }
                }
            }

            var blobRef = builder.CreateBlobAssetReference<PedestrianConfigBlob>(Unity.Collections.Allocator.Persistent);
            builder.Dispose();

            AddBlobAsset(ref blobRef, out _);
            AddComponent(entity, new PedestrianConfig { Value = blobRef });

            AddComponent(entity, new PedestrianState
            {
                Origin = authoring.transform.position,
                StateTimer = 0f,
                IsMoving = false,
                NeedsNewPath = false,
                CurrentAnimationID = 0,
                CurrentMoveSpeed = 0f,
                CurrentTurnSpeed = 120f
            });

            AddComponent(entity, new Health { Current = authoring.MaxHealth, Max = authoring.MaxHealth });
            AddBuffer<PedestrianPathPoint>(entity);

            // --- Buffer of disable targets ---
            var disableBuffer = AddBuffer<PedestrianDisablingObject>(entity);
            if (authoring.ObjectsToDisable != null)
            {
                foreach (var obj in authoring.ObjectsToDisable)
                {
                    if (obj == null) continue;

                    disableBuffer.Add(new PedestrianDisablingObject
                    {
                        ObjectToDisable = GetEntity(obj, TransformUsageFlags.Dynamic)
                    });
                }
            }

            // --- Single shared spawn prefab ---
            if (authoring.PrefabToSpawnOnDeath != null)
            {
                AddComponent(entity, new PedestrianSpawnOnDeath
                {
                    PrefabToSpawn = GetEntity(authoring.PrefabToSpawnOnDeath, TransformUsageFlags.Dynamic)
                });
            }

            AddComponent(entity, new PedestrianActivityState { Phase = ActivityPhase.None });
        }
    }
}