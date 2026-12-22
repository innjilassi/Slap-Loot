using UnityEngine;
using MoreMountains.Feedbacks;
using MoreMountains.FeedbacksForThirdParty;

public class CameraShakeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MMF_Player hitFeedback;

    [Header("Base Shake Velocity (light)")]
    [SerializeField] private Vector3 hitVelocity =
        new Vector3(0.8f, 0.8f, 0.2f);

    [Header("Heavy Shake Velocity")]
    [SerializeField] private Vector3 heavyVelocity =
        new Vector3(1.5f, 1.5f, 0.5f);

    [Header("Dynamic Scaling")]
    [SerializeField] private float globalShakeScale = 1f;

    [Header("Directional Shake")]
    [Tooltip("If true, PlayShakeScaled blends the base velocity toward the hit direction.")]
    [SerializeField] private bool useDirectionalShake = true;

    [Tooltip("How much the hit direction rotates the shake (0 = ignore direction, 1 = fully directional).")]
    [Range(0f, 1f)]
    [SerializeField] private float directionInfluence = 0.6f;

    [Tooltip("Vertical component kept from the base preset when shaking directionally.")]
    [SerializeField] private float directionalUpKeep = 0.5f;

    private MMF_CinemachineImpulseSource impulseFeedback;

    private void Awake()
    {
        if (hitFeedback == null)
        {
            Debug.LogError("CameraShakeController: hitFeedback is not assigned!");
            return;
        }

        impulseFeedback =
            hitFeedback.GetFeedbackOfType<MMF_CinemachineImpulseSource>();

        if (impulseFeedback == null)
        {
            Debug.LogError("Cinemachine Impulse Source feedback not found!");
            return;
        }

        impulseFeedback.Velocity = hitVelocity;
    }

    public void PlayHitShake() => PlayShake(hitVelocity);
    public void PlayHeavyHitShake() => PlayShake(heavyVelocity);

    /// <summary>Non-directional: explicit velocity vector.</summary>
    public void PlayShake(Vector3 velocity)
    {
        if (hitFeedback == null) return;

        if (impulseFeedback != null)
            impulseFeedback.Velocity = velocity * globalShakeScale;

        hitFeedback.PlayFeedbacks();
    }

    /// <summary>Non-directional: scaled light preset.</summary>
    public void PlayShakeScaled(float strength)
    {
        PlayShake(hitVelocity * Mathf.Max(0f, strength));
    }

    /// <summary>
    /// Directional shake: base strength from the light preset, rotated toward
    /// <paramref name="worldDirection"/> (e.g. hand→target on XZ) by directionInfluence.
    /// </summary>
    public void PlayShakeScaled(float strength, Vector3 worldDirection)
    {
        if (hitFeedback == null) return;

        float s = Mathf.Max(0f, strength);
        Vector3 baseVel = hitVelocity * s;

        if (!useDirectionalShake || worldDirection.sqrMagnitude < 1e-4f)
        {
            PlayShake(baseVel);
            return;
        }

        // Flatten incoming direction to XZ so the camera doesn't pitch with the +Y pop.
        Vector3 dir = worldDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f)
        {
            PlayShake(baseVel);
            return;
        }
        dir.Normalize();

        // Magnitude from the base preset, orientation from the hit direction,
        // with a small vertical kick retained so it still feels like a hit.
        float mag = baseVel.magnitude;

        Vector3 directional = dir * mag * directionInfluence
                            + Vector3.up * mag * directionalUpKeep;

        // Blend the non-directional base back in by (1 - influence) so it's never
        // wildly different from the authored preset.
        Vector3 finalVel = Vector3.Lerp(baseVel, directional, directionInfluence);

        PlayShake(finalVel);
    }

    public void SetBaseVelocities(Vector3 light, Vector3 heavy)
    {
        hitVelocity = light;
        heavyVelocity = heavy;
    }

    public void SetGlobalShakeScale(float scale)
    {
        globalShakeScale = Mathf.Max(0f, scale);
    }
}