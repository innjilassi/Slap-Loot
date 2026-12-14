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
        ForwardRight,  // Kept for enum compatibility
        BackwardRight, // Kept for enum compatibility
        Backward,
        BackwardLeft,  // Kept for enum compatibility
        ForwardLeft    // Kept for enum compatibility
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
        [SerializeField] private SlapperController slapperController;

        [Header("Directional Slap (optional cone filter)")]
        [Range(0f, 180f)]
        public float SlapAngle = 180f;

        [Header("Layers")]
        public LayerMask HittableLayers;

        private HashSet<Entity> entitiesInside = new HashSet<Entity>();
        private bool hasHitThisSlap = false;

        void Update()
        {
            bool isSlapping = slapperController.GetIsSlapping();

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

            foreach (var hit in hits)
            {
                Entity hitEntity = hit.Entity;

                if (entityManager.HasComponent<Health>(hitEntity))
                {
                    currentFrameHits.Add(hitEntity);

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

                    // --- CALCULATE DIRECTION (FORWARD OR BACKWARD ONLY) ---
                    float3 slapPosition = slapperController.transform.position;
                    float3 direction = slapPosition - entityPos;
                    direction.y = 0f; 

                    float3 localDirection = math.mul(math.inverse(entityRot), direction);
                    float angle = math.atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;

                    HitDirection hitDirEnum;

                    // If the angle is between -90 and 90, the player is in front.
                    // Otherwise, the player is behind.
                    if (angle >= -90f && angle <= 90f)
                        hitDirEnum = HitDirection.Forward;
                    else
                        hitDirEnum = HitDirection.Backward;

                    if (!hasHitThisSlap)
                    {
                        //Debug.Log($"[Slap] SUCCESS! Hit Pedestrian from their {hitDirEnum}!");
                        hasHitThisSlap = true; 
                    }

                    // --- OPTIONAL DIRECTIONAL CHECK (SLAPPER CONE) ---
                    if (SlapAngle < 180f)
                    {
                        float3 toTarget = math.normalize(entityPos - slapPosition);
                        float dot = math.dot(transform.forward, toTarget);
                        float angleThreshold = math.cos(math.radians(SlapAngle));

                        if (dot < angleThreshold) continue; 
                    }

                    if (!entitiesInside.Contains(hitEntity))
                    {
                        if (!entityManager.HasComponent<DamageRequest>(hitEntity))
                        {
                            float3 positionDiff = entityPos - hit.Position;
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
                                HitDirEnum = hitDirEnum // Pass Forward or Backward
                            });

                            slapperController.Slap(slapSide);

                            Debug.DrawLine(transform.position, hit.Position, Color.green, 1f);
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