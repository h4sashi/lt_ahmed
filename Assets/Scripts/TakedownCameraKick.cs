using Cinemachine;
using UnityEngine;

// A short knock on the takedown camera. TakedownCamera reads its own transform back to smooth its
// movement, so the knock is added to the finished camera state and never touches that transform.
public sealed class TakedownCameraKick : CinemachineExtension
{
    const float SettleSeconds = 0.3f, Cycles = 2.5f;
    // At full strength: metres the picture drops and degrees it tilts.
    const float Drop = 0.11f, Tilt = 0.9f;

    float strength, elapsed = SettleSeconds;

    // Current offset: -1 to 1 at full strength, 0 at rest.
    public float Amount { get; private set; }

    float Fade => Mathf.Clamp01(1f - elapsed / SettleSeconds);

    public void Kick(float wanted)
    {
        // A light knock must not cut a stronger one short.
        if (wanted <= strength * Fade * Fade) return;
        strength = Mathf.Clamp01(wanted);
        elapsed = 0f;
        Publish();
    }

    public void Advance(float deltaTime)
    {
        if (elapsed >= SettleSeconds) return;
        elapsed += deltaTime;
        Publish();
    }

    public void Clear()
    {
        if (elapsed >= SettleSeconds && Amount == 0f) return;
        elapsed = SettleSeconds;
        Publish();
    }

    void Publish()
    {
        Amount = elapsed >= SettleSeconds ? 0f
            : -strength * Fade * Fade * Mathf.Cos(elapsed / SettleSeconds * Cycles * 2f * Mathf.PI);
        // TakedownCamera has already published this frame's state, so refresh it.
        if (VirtualCamera != null && VirtualCamera.isActiveAndEnabled)
            VirtualCamera.InternalUpdateCameraState(Vector3.up, -1f);
    }

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize || Amount == 0f) return;
        state.PositionCorrection += state.RawOrientation * new Vector3(Amount * 0.3f, Amount, 0f) * Drop;
        state.OrientationCorrection *= Quaternion.Euler(Amount * -Tilt, 0f, Amount * Tilt * 0.5f);
    }
}
