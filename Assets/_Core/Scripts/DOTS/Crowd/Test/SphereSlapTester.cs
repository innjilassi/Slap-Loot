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
        [SerializeField] private Transform HitDedectionTransform;
        [SerializeField] private SlapperController slapperController;
        [SerializeField] private ParticleSystem slapEffectCommon;
        [SerializeField] private ParticleSystem slapEffectRare;
        [Range(0f, 1f)]
        [SerializeField] private float rareEffectChance = 0.1f;

        [Header("Effect Size Variation")]
        [SerializeField] private float minEffectScale = 0.7f;
        [SerializeField] private float maxEffectScale = 1.3f;

        [Header("Camera Shake")]
        [SerializeField] private CameraShakeController cameraShake;
        [Tooltip("Multiplier applied on top of the force-derived strength for this hand.")]
        [SerializeField] private float handShakeMultiplier = 1f;

        [Header("Directional Slap (optional cone filter)")]
        [Range(0f, 180f)]
        public float SlapAngle = 180f;

        [Header("Layers")]
        public LayerMask HittableLayers;

        [Header("Direction Calculation Delay")]
        [Tooltip("Seconds after slap start before direction/damage is applied")]
        public float DirectionDelay = 0.1f;

        [Header("Re-Hit While In Contact")]
        [Tooltip("Seconds between repeated hits on an entity that stays inside the slap box.")]
        public float ReHitInterval = 1.5f;

        private HashSet<Entity> entitiesInside = new HashSet<Entity>();
        private Dictionary<Entity, float> lastHitTime = new Dictionary<Entity, float>();

        private bool _wasSlappingLastFrame = false;
        private float _slapStartTime = 0f;

        [SerializeField] private bool selfTick = false;

        void Update()
        {
            if (selfTick)
                Tick(null);
        }

        public void Tick(HashSet<Entity> claimedThisFrame)
        {
            bool isSlapping = slapperController.CanSlap();

            if (isSlapping && !_wasSlappingLastFrame)
            {
                _slapStartTime = Time.time;
                entitiesInside.Clear();
                lastHitTime.Clear();
            }
            _wasSlappingLastFrame = isSlapping;

            if (!isSlapping) return;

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
            bool delayPassed = (Time.time - _slapStartTime) >= DirectionDelay;

            foreach (var hit in hits)
            {
                Entity hitEntity = hit.Entity;

                if (entityManager.HasComponent<RagdollTag>(hitEntity)) continue;

                if (entityManager.HasComponent<Health>(hitEntity))
                {
                    currentFrameHits.Add(hitEntity);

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

                    // --- FACING DIRECTION ---
                    Vector3 playerForward = slapperController.transform.forward;
                    Vector3 enemyForward = math.mul(entityRot, new float3(0, 0, 1));

                    playerForward.y = 0f;
                    enemyForward.y = 0f;
                    playerForward.Normalize();
                    enemyForward.Normalize();

                    float angle = Vector3.SignedAngle(playerForward, enemyForward, Vector3.up);

                    HitDirection hitDirEnum;
                    if (angle >= -45f && angle < 45f)
                        hitDirEnum = HitDirection.Backward;
                    else if (angle >= 45f && angle < 135f)
                        hitDirEnum = HitDirection.Right;
                    else if (angle >= -135f && angle < -45f)
                        hitDirEnum = HitDirection.Left;
                    else
                        hitDirEnum = HitDirection.Forward;

                    // --- CONE FILTER ---
                    if (SlapAngle < 180f)
                    {
                        float3 handPos = HitDedectionTransform.transform.position;
                        float3 toTarget = math.normalize(entityPos - handPos);
                        float dot = math.dot(transform.forward, toTarget);
                        float angleThreshold = math.cos(math.radians(SlapAngle));
                        if (dot < angleThreshold) continue;
                    }

                    // --- RE-HIT / NEW CONTACT ---
                    bool isNewContact = !entitiesInside.Contains(hitEntity);
                    bool canReHit = lastHitTime.TryGetValue(hitEntity, out float prevHit) &&
                                    (Time.time - prevHit) >= ReHitInterval;

                    if (!isNewContact && !canReHit) continue;

                    if (!entityManager.HasComponent<DamageRequest>(hitEntity))
                    {
                        // --- CROSS-HAND DEDUPE ---
                        if (claimedThisFrame != null && !claimedThisFrame.Add(hitEntity))
                            continue;

                        float3 handPos = HitDedectionTransform.transform.position;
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

                        lastHitTime[hitEntity] = Time.time;

                        Debug.Log($"[Slap {slapSide}] Hit {hitDirEnum}! (Angle: {angle:F1}°)");

                        slapperController.Slap(slapSide);

                        Debug.DrawLine(handPos, hit.Position, Color.green, 1f);

                        // --- PARTICLE EFFECT + SHAKE (shared rare roll) ---
                        bool isRare = UnityEngine.Random.value < rareEffectChance;

                        ParticleSystem chosenEffect = isRare ? slapEffectRare : slapEffectCommon;
                        if (chosenEffect != null)
                        {
                            float s = UnityEngine.Random.Range(minEffectScale, maxEffectScale);
                            chosenEffect.transform.position = hit.Position;
                            chosenEffect.transform.localScale = Vector3.one * s;
                            chosenEffect.Play();
                        }

                        // --- CAMERA SHAKE (dynamic strength + directional) ---
                        if (cameraShake != null)
                        {
                            float strength = Mathf.Max(0.2f, SlapForce * 0.04f);
                            if (isRare) strength *= 1.8f;
                            strength *= Mathf.Max(0f, handShakeMultiplier);

                            // Direction from the hand toward the target, flattened to XZ.
                            Vector3 handPosV = HitDedectionTransform.position;
                            Vector3 targetPosV = new Vector3(entityPos.x, entityPos.y, entityPos.z);
                            Vector3 shakeDir = targetPosV - handPosV;
                            shakeDir.y = 0f;

                            cameraShake.PlayShakeScaled(strength, shakeDir);
                        }
                    }
                }
            }

            if (entitiesInside.Count > 0)
            {
                var toRemove = new List<Entity>();
                foreach (var e in entitiesInside)
                    if (!currentFrameHits.Contains(e))
                        toRemove.Add(e);
                foreach (var e in toRemove)
                    lastHitTime.Remove(e);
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