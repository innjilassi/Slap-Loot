using Unity.Entities;
using Rukhanka;
using UnityEngine;

namespace SlapGame
{
    [UpdateBefore(typeof(RukhankaAnimationSystemGroup))] 
    public partial class PedestrianAnimationBridgeSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (pedState, parameters, indexTable) in
                     SystemAPI.Query<RefRO<PedestrianState>, 
                                     DynamicBuffer<AnimatorControllerParameterComponent>,
                                     RefRO<AnimatorControllerParameterIndexTableComponent>>())
            {
                var animator = new AnimatorParametersAspect(parameters, indexTable.ValueRO);
                animator.SetIntParameter(new FastAnimatorParameter("ActionID"), pedState.ValueRO.CurrentAnimationID);
            }
        }
    }
}