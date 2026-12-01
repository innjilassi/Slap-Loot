using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;

namespace SlapGame
{
    public struct Interactable : IComponentData
    {
        public bool IsOccupied;
        public Entity ReservedBy;    
        public float3 TargetPosition;
        public float3 TargetForward;
        public float MinTime;        
        public float MaxTime;        
    }

    // NEW: This buffer holds the list of animation IDs
    public struct InteractableAnimation : IBufferElementData
    {
        public int AnimationID;
    }

    public enum ActivityPhase { None, Searching, MovingToInteractable, AligningToTarget, UsingInteractable }
    
    public struct PedestrianActivityState : IComponentData
    {
        public ActivityPhase Phase;
        public Entity TargetInteractable;
        public float Timer;
        public float CooldownTimer;
        public float3 TargetPos;
        public float3 TargetRot;
        public int TargetAnimationID; 
    }
}