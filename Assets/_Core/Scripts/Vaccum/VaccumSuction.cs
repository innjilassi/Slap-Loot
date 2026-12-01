using UnityEngine;
using Unity.Entities;
using Unity.Physics;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Transforms;

namespace SlapGame
{
    public class VacuumSuction : MonoBehaviour
    {
        [Header("Vacuum Settings")]
        public float SuctionDistance = 8f;
        public float InnerRadius = 1f;
        public float OuterRadius = 5f;
        public float SuctionForce = 25f;
        public LayerMask VacuumableLayer;
        public Transform SuctionPoint;

        public SlapperController SlapperController;

        [Header("Visuals")]
        public bool DrawDebugGizmos = true;
        public GameObject Visual;

        private EntityManager entityManager;
        private EntityQuery physicsBodyQuery;

        private bool _wasVacuuming;

        void Start()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;

            entityManager = world.EntityManager;

            physicsBodyQuery = entityManager.CreateEntityQuery(
                typeof(PhysicsVelocity),
                typeof(PhysicsMass),
                typeof(PhysicsCollider),
                typeof(LocalTransform)
            );

            // Start hidden if we're not vacuuming
            if (Visual != null) Visual.SetActive(false);
        }

        void Update()
        {
            // --- VISUAL STATE (every frame) ---
            bool isVacuuming = SlapperController != null && SlapperController.GetIsVacuuming();

            if (Visual != null && Visual.activeSelf != isVacuuming)
                Visual.SetActive(isVacuuming);

            _wasVacuuming = isVacuuming;
        }

        void FixedUpdate()
        {
            if (entityManager == null || !entityManager.World.IsCreated) return;

            // --- GATE: do nothing unless vacuuming ---
            if (SlapperController == null || !SlapperController.GetIsVacuuming())
                return;

            float3 vacuumPos = transform.position;
            float3 vacuumForward = transform.forward;
            float3 suctionPos = SuctionPoint != null ? (float3)SuctionPoint.position : vacuumPos;

            var entities   = physicsBodyQuery.ToEntityArray(Allocator.Temp);
            var transforms = physicsBodyQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            var velocities = physicsBodyQuery.ToComponentDataArray<PhysicsVelocity>(Allocator.Temp);
            var colliders  = physicsBodyQuery.ToComponentDataArray<PhysicsCollider>(Allocator.Temp);

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                Entity e = entities[i];

                uint belongsTo = colliders[i].Value.Value.GetCollisionFilter().BelongsTo;
                if ((belongsTo & VacuumableLayer.value) == 0) continue;

                float3 entityPos = transforms[i].Position;
                var velocity = velocities[i];

                float distToSuction = math.distance(entityPos, suctionPos);
                if (distToSuction < 1.0f)
                {
                    DestroyEntityRecursive(ref entityManager, ecb, e);
                    continue;
                }

                float3 toEntity = entityPos - vacuumPos;
                float forwardDist = math.dot(toEntity, vacuumForward);

                if (forwardDist > 0 && forwardDist < SuctionDistance)
                {
                    float3 axisPoint = vacuumPos + (vacuumForward * forwardDist);
                    float radialDist = math.distance(entityPos, axisPoint);
                    float currentMaxRadius = math.lerp(InnerRadius, OuterRadius, forwardDist / SuctionDistance);

                    if (radialDist <= currentMaxRadius)
                    {
                        float3 pullDir = math.normalize(suctionPos - entityPos);
                        float strengthMultiplier = 1f - (forwardDist / SuctionDistance);

                        velocity.Linear += pullDir * SuctionForce * strengthMultiplier * UnityEngine.Time.fixedDeltaTime;

                        velocity.Angular += new float3(
                            UnityEngine.Random.Range(-1f, 1f),
                            UnityEngine.Random.Range(-1f, 1f),
                            UnityEngine.Random.Range(-1f, 1f)) * 2f;

                        entityManager.SetComponentData(e, velocity);
                    }
                }
            }

            entities.Dispose();
            transforms.Dispose();
            velocities.Dispose();
            colliders.Dispose();

            ecb.Playback(entityManager);
            ecb.Dispose();
        }

        private void DestroyEntityRecursive(ref EntityManager em, EntityCommandBuffer ecb, Entity entity)
        {
            if (em.HasBuffer<Child>(entity))
            {
                var children = em.GetBuffer<Child>(entity);
                foreach (var child in children)
                    DestroyEntityRecursive(ref em, ecb, child.Value);
            }
            ecb.DestroyEntity(entity);
        }

        private void OnDrawGizmos()
        {
            if (!DrawDebugGizmos) return;
            if (SlapperController != null && !SlapperController.GetIsVacuuming()) return;

            Gizmos.color = Color.cyan;

            Vector3 innerCenter = transform.position + (transform.forward * 0.1f);
            Gizmos.DrawWireSphere(innerCenter, InnerRadius);

            Vector3 outerCenter = transform.position + (transform.forward * SuctionDistance);
            Gizmos.DrawWireSphere(outerCenter, OuterRadius);

            Vector3 right1 = transform.position + (transform.right * InnerRadius);
            Vector3 right2 = outerCenter + (transform.right * OuterRadius);
            Gizmos.DrawLine(right1, right2);

            Vector3 left1 = transform.position + (-transform.right * InnerRadius);
            Vector3 left2 = outerCenter + (-transform.right * OuterRadius);
            Gizmos.DrawLine(left1, left2);

            Vector3 up1 = transform.position + (transform.up * InnerRadius);
            Vector3 up2 = outerCenter + (transform.up * OuterRadius);
            Gizmos.DrawLine(up1, up2);

            Vector3 down1 = transform.position + (-transform.up * InnerRadius);
            Vector3 down2 = outerCenter + (-transform.up * OuterRadius);
            Gizmos.DrawLine(down1, down2);

            if (SuctionPoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(SuctionPoint.position, 1.0f);
            }
        }
    }
}