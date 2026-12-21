using UnityEngine;
using Unity.Entities;
using Unity.Physics;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Transforms;
using System.Collections.Generic;

namespace SlapGame
{
    public enum HitDirection
    {
        Forward,
        Backward,
        Right,
        Left
    }

    public class SphereSlapTester : MonoBehaviour
    {
        [Header("Box Slap Shape")]
        public Vector3 SlapBoxSize = new Vector3(2f, 2f, 1.5f);
        public Vector3 SlapBoxOffset = new Vector3(0f, 0f, 0.75f);
        public Vector3 SlapBoxRotation = Vector3.zero;

        public float SlapDamage = 100f;
        public float SlapForce = 25f;

        [SerializeField] private SlapSide slapSide;
        [SerializeField] private Transform handTransform;
        [SerializeField] private SlapperController slapperController;

        [Header("Directional Slap (optional cone filter)")]
        [Range(0f, 180f)]
        public float SlapAngle = 180f;

        [Header("Layers")]
        public LayerMask HittableLayers;

        [Header("Direction Calculation Delay")]
        [Tooltip("Seconds after slap start before direction/damage is applied")]
        public float DirectionDelay = 0.1f;

        private HashSet<Entity> entitiesInside = new HashSet<Entity>();
        private bool hasHitThisSlap = false;

        // --- Delay tracking ---
        private bool _wasSlappingLastFrame = false;
        private float _slapStartTime = 0f;

        void Update()
        {
            bool isSlapping = slapperController.CanSlap();

            // Reset on slap start
            if (isSlapping && !_wasSlappingLastFrame)
            {
                _slapStartTime = Time.time;
                hasHitThisSlap = false;
                entitiesInside.Clear();
            }
            _wasSlappingLastFrame = isSlapping;

            if (!isSlapping)
            {
                hasHitThisSlap = false;
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;

            var entityManager = world.EntityManager;
            var physicsWorldQuery = entityManager.CreateEntityQuery(typeof(PhysicsWorldSingleton));
            if (physicsWorldQuery.IsEmpty) return;

            var physicsWorld = physicsWorldQuery.GetSingleton<PhysicsWorldSingleton>();

            var boxGeometry = new BoxGeometry
            {
                Center = float3.zero,
                Size = (float3)SlapBoxSize,
                Orientation = quaternion.identity,
                BevelRadius = 0f
            };
            var boxCollider = Unity.Physics.BoxCollider.Create(boxGeometry);

            uint collidesWithMask = (uint)HittableLayers.value;
            boxCollider.Value.SetCollisionFilter(new CollisionFilter
            {
                BelongsTo = ~0u,
                CollidesWith = collidesWithMask,
                GroupIndex = 0
            });

            var input = new ColliderCastInput(
                boxCollider,
                GetBoxCenter(),
                GetBoxCenter(),
                GetBoxRotation()
            );

            NativeList<ColliderCastHit> hits = new NativeList<ColliderCastHit>(Allocator.Temp);
            physicsWorld.CollisionWorld.CastCollider(input, ref hits);

            HashSet<Entity> currentFrameHits = new HashSet<Entity>();

            // --- CHECK THE DELAY ---
            bool delayPassed = (Time.time - _slapStartTime) >= DirectionDelay;

            foreach (var hit in hits)
            {
                Entity hitEntity = hit.Entity;

                // Skip ragdolled entities
                if (entityManager.HasComponent<RagdollTag>(hitEntity)) continue;

                if (entityManager.HasComponent<Health>(hitEntity))
                {
                    currentFrameHits.Add(hitEntity);

                    // Skip direction/damage until the delay has passed
                    if (!delayPassed) continue;

                    float3 entityPos;
                    quaternion entityRot;

                    if (entityManager.HasComponent<LocalToWorld>(hitEntity))
                    {
                        var ltw = entityManager.GetComponentData<LocalToWorld>(hitEntity);
                        entityPos = ltw.Position;
                        entityRot = ltw.Rotation;
                    }
                    else
                    {
                        var lt = entityManager.GetComponentData<LocalTransform>(hitEntity);
                        entityPos = lt.Position;
                        entityRot = lt.Rotation;
                    }

                    // --- CALCULATE DIRECTION (FACING-DIRECTION BASED) ---
                    Vector3 playerForward = slapperController.transform.forward;
                    Vector3 enemyForward = math.mul(entityRot, new float3(0, 0, 1));

                    playerForward.y = 0f;
                    enemyForward.y = 0f;
                    playerForward.Normalize();
                    enemyForward.Normalize();

                    float angle = Vector3.SignedAngle(playerForward, enemyForward, Vector3.up);

                    HitDirection hitDirEnum;

                    if (angle >= -45f && angle < 45f)
                        hitDirEnum = HitDirection.Backward;      // Facing same way
                    else if (angle >= 45f && angle < 135f)
                        hitDirEnum = HitDirection.Right;          // Enemy facing right of player
                    else if (angle >= -135f && angle < -45f)
                        hitDirEnum = HitDirection.Left;           // Enemy facing left of player
                    else
                        hitDirEnum = HitDirection.Forward;        // Facing each other

                    if (!hasHitThisSlap)
                    {
                        Debug.Log($"[Slap] SUCCESS! Hit Pedestrian from their {hitDirEnum}! (Angle: {angle:F1}°)");
                        hasHitThisSlap = true;
                    }

                    // --- OPTIONAL DIRECTIONAL CHECK (SLAPPER CONE) ---
                    if (SlapAngle < 180f)
                    {
                        float3 handPos = handTransform.transform.position;
                        float3 toTarget = math.normalize(entityPos - handPos);
                        float dot = math.dot(transform.forward, toTarget);
                        float angleThreshold = math.cos(math.radians(SlapAngle));

                        if (dot < angleThreshold) continue;
                    }

                    if (!entitiesInside.Contains(hitEntity))
                    {
                        if (!entityManager.HasComponent<DamageRequest>(hitEntity))
                        {
                            float3 handPos = handTransform.transform.position;
                            float3 positionDiff = entityPos - handPos;
                            float3 hitDir;

                            if (math.lengthsq(positionDiff) > 0.01f)
                                hitDir = math.normalize(positionDiff);
                            else
                                hitDir = math.normalize(transform.forward);

                            hitDir = math.normalize(hitDir + new float3(0, 0.2f, 0));

                            entityManager.AddComponentData(hitEntity, new DamageRequest
                            {
                                Amount = SlapDamage,
                                HitPosition = hit.Position,
                                HitDirection = hitDir,
                                Force = SlapForce,
                                HitDirEnum = hitDirEnum
                            });

                            slapperController.Slap(slapSide);

                            Debug.DrawLine(handPos, hit.Position, Color.green, 1f);
                        }
                    }
                }
            }

            entitiesInside = currentFrameHits;
            hits.Dispose();
            boxCollider.Dispose();
        }

        private Vector3 GetBoxCenter()
        {
            return transform.position + transform.TransformDirection(SlapBoxOffset);
        }

        private quaternion GetBoxRotation()
        {
            Quaternion rot = transform.rotation * Quaternion.Euler(SlapBoxRotation);
            return rot;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(GetBoxCenter(), GetBoxRotation(), SlapBoxSize);
            Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, transform.forward * 1f);
        }
    }

    public enum SlapSide : byte
    {
        Left,
        Right
    }
}