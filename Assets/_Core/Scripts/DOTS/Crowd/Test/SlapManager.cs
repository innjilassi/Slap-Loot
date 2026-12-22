using UnityEngine;
using Unity.Entities;
using System.Collections.Generic;

namespace SlapGame
{
    /// <summary>
    /// Owns both SphereSlapTester hands and ticks them in a fixed order
    /// (left first, then right), sharing a per-frame claim set so a target
    /// in the middle of both boxes is only hit once per frame.
    /// </summary>
    public class SlapManager : MonoBehaviour
    {
        [SerializeField] private SphereSlapTester leftHand;
        [SerializeField] private SphereSlapTester rightHand;

        private readonly HashSet<Entity> _claimedThisFrame = new HashSet<Entity>();

        void Update()
        {
            _claimedThisFrame.Clear();

            if (leftHand != null)
                leftHand.Tick(_claimedThisFrame);

            if (rightHand != null)
                rightHand.Tick(_claimedThisFrame);
        }
    }
}