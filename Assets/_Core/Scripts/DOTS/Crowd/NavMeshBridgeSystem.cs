using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

namespace SlapGame
{
    public partial class NavMeshBridgeSystem : SystemBase
    {
        private const int   MaxTargetAttempts    = 15; 
        private const float SampleRadius         = 2.0f; // Bridging small gaps at doorways
        private const float FinalCornerTolerance = 1.0f;

        private readonly NavMeshPath _scratchPath = new NavMeshPath();

        protected override void OnUpdate()
        {
            foreach (var (pedState, transform, pathBuffer, config, entity) in
                     SystemAPI.Query<RefRW<PedestrianState>,
                                     RefRO<LocalTransform>,
                                     DynamicBuffer<PedestrianPathPoint>,
                                     RefRO<PedestrianConfig>>()
                                     .WithEntityAccess())
            {
                if (!pedState.ValueRO.NeedsNewPath) continue;

                float3 from = transform.ValueRO.Position;

                // Try to find a natural, reachable wandering target
                if (TrySampleReachableTarget(from, out float3 target, out NavMeshPath validPath))
                {
                    pedState.ValueRW.TargetPosition = target;
                    pedState.ValueRW.NeedsNewPath   = false;

                    pathBuffer.Clear();
                    for (int i = 1; i < validPath.corners.Length; i++)
                    {
                        pathBuffer.Add(new PedestrianPathPoint { Value = validPath.corners[i] });
                    }

                    // --- GIZMOS: Draw the valid path in Green ---
                    Debug.DrawLine(from, validPath.corners[1], Color.green, 2.0f);
                    for (int i = 1; i < validPath.corners.Length - 1; i++)
                    {
                        Debug.DrawLine(validPath.corners[i], validPath.corners[i+1], Color.green, 2.0f);
                    }
                }
                else
                {
                    // Failed to find a path (e.g. trapped in a corner).
                    // Go idle and try again next frame.
                    pedState.ValueRW.NeedsNewPath = false;
                    pathBuffer.Clear(); 
                    
                    Debug.DrawLine(from, from + new float3(0, 2, 0), Color.red, 1.0f);
                }
            }
        }

        private bool TrySampleReachableTarget(float3 from, out float3 target, out NavMeshPath path)
        {
            target = default;
            path   = _scratchPath;

            for (int attempt = 0; attempt < MaxTargetAttempts; attempt++)
            {
                // 1. Pick a completely random angle (0 to 360 degrees)
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float3 dir  = new float3(math.cos(angle), 0f, math.sin(angle));

                // 2. Pick a natural walking distance (5 to 15 meters)
                // This allows them to walk out of doors and down hallways!
                float dist = UnityEngine.Random.Range(5f, 15f);
                
                // 3. Base the target off their CURRENT position, not Origin
                float3 candidate = from + dir * dist;

                // 4. Snap to NavMesh. Use a generous radius (2.0f) to help them find the hallway through a door.
                if (!NavMesh.SamplePosition(candidate, out var hit, SampleRadius, NavMesh.AllAreas))
                    continue;

                // 5. Calculate Path
                if (!NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, _scratchPath))
                    continue;

                // 6. Reject partial paths (walls, closed doors)
                if (_scratchPath.status != NavMeshPathStatus.PathComplete)
                    continue;

                // 7. Ensure they actually walk a decent distance (at least 3 meters)
                if (_scratchPath.corners.Length < 2)
                    continue;
                    
                float3 finalCorner = _scratchPath.corners[_scratchPath.corners.Length - 1];
                if (math.distance(from, finalCorner) < 3f)
                    continue;

                // Success! Return the valid target and path.
                target = hit.position;
                return true;
            }

            return false;
        }
    }
}