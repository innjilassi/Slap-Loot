using Unity.Entities;
using UnityEngine;
using Unity.Collections;
using Unity.Mathematics;

namespace SlapGame
{
    public class InteractableAuthoring : MonoBehaviour
    {
        [Tooltip("Add all the animations that can be played here")]
        public int[] AnimationIDs = new int[] { 5 }; 
        
        public GameObject TargetPoint;
        
        [Header("Interaction Time")]
        public float MinTime = 5f;
        public float MaxTime = 10f;
    }

    public class InteractableBaker : Baker<InteractableAuthoring>
    {
        public override void Bake(InteractableAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            
            float3 pos = authoring.transform.position;
            float3 forward = authoring.transform.forward;

            if (authoring.TargetPoint != null)
            {
                pos = authoring.TargetPoint.transform.position;
                forward = authoring.TargetPoint.transform.forward;
            }

            AddComponent(entity, new Interactable
            {
                IsOccupied = false,
                ReservedBy = Entity.Null,
                TargetPosition = pos,
                TargetForward = forward,
                MinTime = authoring.MinTime,
                MaxTime = authoring.MaxTime
            });

            // Add the buffer and fill it with the IDs
            var buffer = AddBuffer<InteractableAnimation>(entity);
            foreach (var id in authoring.AnimationIDs)
            {
                buffer.Add(new InteractableAnimation { AnimationID = id });
            }
        }
    }
}