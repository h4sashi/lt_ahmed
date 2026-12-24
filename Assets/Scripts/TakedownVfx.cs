using System;
using UnityEngine;

// Plays the effects of a secondary takedown on the attacker's animation clock. Runs after PlacePair and
// TakedownContact (60) have put both bodies in their final pose, and before the Cinemachine brain (100).
[DisallowMultipleComponent, DefaultExecutionOrder(70)]
public sealed class TakedownVfx : MonoBehaviour
{
    const float LookFadeSeconds = 0.15f;
    // How near the floor the guard's hips are when they have landed, as a share of a character's height.
    const float LandedHips = 0.24f;
    static readonly Color DustColor = new Color(0.7f, 0.63f, 0.53f), ChipColor = new Color(0.52f, 0.5f, 0.47f);
    static readonly Color TrailColor = new Color(0.72f, 0.81f, 0.89f);
    static readonly HumanBodyBones[] StrikingBones = {
        HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
        HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
    static readonly HumanBodyBones[] StruckBones = { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips };
    static readonly RaycastHit[] hits = new RaycastHit[24];
    static readonly Vector3[] up = { Vector3.up };
    static readonly Color[] ambient = new Color[1];

    TakedownVfxRig rig;
    TakedownCameraKick kick;
    SecondaryTakedowns settings;
    SecondaryTakedowns.Move move;
    Animator attacker, victim;
    readonly Transform[] striking = new Transform[6], struck = new Transform[3];
    Transform guardHips;
    int attackerState;
    float clipLength;
    Color tone;
    Transform lens;
    bool[] fired = new bool[16];
    bool playing, paused, defaultImpactDone, guardStood, lowQuality;

    public bool IsPlaying => playing;
    public int FiredCues { get; private set; }
    public TakedownVfxRig Rig => rig;
    public TakedownCameraKick CameraKick => kick;
    public float LookWeight => rig != null ? rig.slowLook.weight : 0f;
    public int LiveParticles => rig != null ? rig.floorDust.particleCount + rig.dust.particleCount + rig.chips.particleCount : 0;
    public event Action<SecondaryTakedowns.VfxKind, Vector3> CueFired;

    static float Height => CharacterVisualScale.GameplayHeight;

    // Made while the scene loads, so nothing is created during a move.
    public void Prepare(SecondaryTakedowns asset)
    {
        settings = asset;
        if (rig != null || asset == null || asset.vfxRig == null) return;
        rig = Instantiate(asset.vfxRig);
        rig.name = asset.vfxRig.name;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rig.gameObject, gameObject.scene);
        ClearAll();
    }

    public void Begin(SecondaryTakedowns asset, SecondaryTakedowns.Move played, Animator player, Animator guard,
        int state, float length, TakedownCamera camera)
    {
        Cancel();
        if (!isActiveAndEnabled || asset == null || !asset.vfxEnabled || played == null || player == null || guard == null) return;
        Prepare(asset);
        if (rig == null) return;
        move = played;
        attacker = player;
        victim = guard;
        attackerState = state;
        clipLength = length;
        for (int index = 0; index < striking.Length; index++) striking[index] = Bone(player, StrikingBones[index]);
        for (int index = 0; index < struck.Length; index++) struck[index] = Bone(guard, StruckBones[index]);
        guardHips = Bone(guard, HumanBodyBones.Hips);
        if (fired.Length < move.vfx.Length) fired = new bool[move.vfx.Length];
        Array.Clear(fired, 0, fired.Length);
        FiredCues = 0;
        defaultImpactDone = guardStood = false;
        lowQuality = QualitySettings.GetQualityLevel() == 0;
        // Unlit dust would shine in a dark mission and look yellow in a cold one, so light it like its surroundings.
        RenderSettings.ambientProbe.Evaluate(up, ambient);
        Light sun = RenderSettings.sun;
        tone = ambient[0] + (sun != null && sun.isActiveAndEnabled ? sun.color * sun.intensity * 0.6f : Color.white * 0.15f);
        float bright = Mathf.Max(0.01f, tone.maxColorComponent);
        // Half the tint: enough to belong to the scene, and still dust rather than mist.
        tone = Color.Lerp(tone, Color.white * bright, 0.5f) * (Mathf.Clamp(bright, 0.35f, 1f) / bright);
        lens = camera != null && camera.VirtualCamera != null ? camera.VirtualCamera.transform : null;
        kick = null;
        if (camera != null && camera.VirtualCamera != null && !camera.VirtualCamera.TryGetComponent(out kick))
            kick = camera.VirtualCamera.gameObject.AddComponent<TakedownCameraKick>();
        if (kick != null) kick.Clear();
        playing = true;
        paused = false;
    }

    static Transform Bone(Animator actor, HumanBodyBones bone)
    {
        Transform found = actor.isHuman ? actor.GetBoneTransform(bone) : null;
        return found != null ? found : actor.transform;
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (rig == null) return;
        if (value) { rig.floorDust.Pause(); rig.dust.Pause(); rig.chips.Pause(); }
        else { rig.floorDust.Play(); rig.dust.Play(); rig.chips.Play(); }
    }

    // The move ended by itself: whatever its last frame skipped still happens, and the dust settles.
    public void Finish()
    {
        if (!playing) return;
        FireUpTo(1f);
        Stop();
    }

    // Interrupted: nothing may be left on screen.
    public void Cancel()
    {
        if (playing) ClearAll();
    }

    public void ClearAll()
    {
        Stop();
        if (rig == null) return;
        rig.floorDust.Clear();
        rig.dust.Clear();
        rig.chips.Clear();
        SetPaused(false);
    }

    void Stop()
    {
        playing = false;
        move = null;
        attacker = victim = null;
        if (kick != null) kick.Clear();
        if (rig == null) return;
        SetLook(0f);
        foreach (TrailRenderer trail in rig.trails)
        {
            trail.emitting = false;
            trail.Clear();
        }
    }

    void OnDisable() => ClearAll();
    void OnDestroy() { if (rig != null) Destroy(rig.gameObject); }

    void LateUpdate()
    {
        if (!playing || paused) return;
        if (attacker == null || victim == null) { Cancel(); return; }
        AnimatorStateInfo state = attacker.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != attackerState) return;
        float phase = Mathf.Clamp01(state.normalizedTime);
        float step = TakedownClock.DeltaTime;
        // Advance first, so a knock starting now is seen at full strength.
        if (kick != null) kick.Advance(step);
        FireUpTo(phase);
        bool slow = !lowQuality && move.IsSlowAt(phase, clipLength);
        SetLook(Mathf.MoveTowards(rig.slowLook.weight, slow ? settings.vfxIntensity : 0f, step / LookFadeSeconds));
        UpdateTrails(phase);
    }

    void SetLook(float weight)
    {
        rig.slowLook.weight = weight;
        if (rig.slowLook.enabled != weight > 0f) rig.slowLook.enabled = weight > 0f;
    }

    // Slow frames can pass several cues at once; each still plays, once.
    void FireUpTo(float phase)
    {
        SecondaryTakedowns.VfxCue[] cues = move.vfx;
        for (int index = 0; index < cues.Length; index++)
        {
            if (fired[index] || phase < cues[index].phase) continue;
            fired[index] = true;
            Fire(cues[index].kind, cues[index].limb, cues[index].size);
        }
        if (cues.Length > 0 || defaultImpactDone) return;
        // No effects set up for this move: at least mark the guard hitting the floor.
        float height = guardHips.position.y - Floor(guardHips.position);
        if (height > Height * LandedHips * 1.6f) guardStood = true;
        else if (guardStood && height < Height * LandedHips)
        {
            defaultImpactDone = true;
            Fire(SecondaryTakedowns.VfxKind.GroundImpact, SecondaryTakedowns.VfxLimb.Nearest, 1f);
        }
    }

    void Fire(SecondaryTakedowns.VfxKind kind, SecondaryTakedowns.VfxLimb limb, float size)
    {
        FiredCues++;
        Vector3 at;
        switch (kind)
        {
            case SecondaryTakedowns.VfxKind.TakeOff:
                at = OnFloor(striking[0].position.y <= striking[1].position.y ? striking[0].position : striking[1].position);
                Puff(at, 6, size, 0.75f);
                break;
            case SecondaryTakedowns.VfxKind.Landing:
                at = OnFloor((striking[0].position + striking[1].position) * 0.5f);
                Puff(at, 6, size, 0.85f);
                Knock(0.15f);
                break;
            case SecondaryTakedowns.VfxKind.Strike:
                at = LimbPosition(limb);
                // The bone is inside the bodies. Off the clothing means on the side that is seen.
                if (lens != null) at += (lens.position - at).normalized * Height * 0.1f;
                for (int count = Amount(5); count > 0; count--)
                    Dust(rig.dust, at + UnityEngine.Random.insideUnitSphere * Height * 0.03f,
                        UnityEngine.Random.insideUnitSphere * Height * 0.28f, Height * 0.17f * size, 0.5f, 0.7f);
                Knock(0.35f);
                break;
            default:
                at = OnFloor(guardHips.position);
                Impact(at, size);
                Knock(1f);
                break;
        }
        CueFired?.Invoke(kind, at);
    }

    void Knock(float strength)
    {
        if (kick != null && settings.cameraKick > 0f) kick.Kick(strength * settings.cameraKick);
    }

    int Amount(int full) => Mathf.CeilToInt(full * settings.vfxIntensity * (lowQuality ? 0.5f : 1f));

    // Low dust creeping outward from a point on the floor.
    void Puff(Vector3 floor, int full, float size, float spread)
    {
        int count = Amount(full);
        float turn = UnityEngine.Random.value * 360f;
        for (int index = 0; index < count; index++)
        {
            Vector3 way = Quaternion.Euler(0f, turn + index * 360f / count, 0f) * Vector3.forward;
            float reach = UnityEngine.Random.Range(0.6f, 1f) * size;
            Dust(rig.floorDust, floor + (way * 0.05f + Vector3.up * 0.02f) * Height, way * spread * Height * 0.5f * reach,
                Height * 0.26f * size, 0.7f, 0.7f);
        }
    }

    void Impact(Vector3 floor, float size)
    {
        int ring = Amount(18), wisps = Amount(5);
        float turn = UnityEngine.Random.value * 360f;
        for (int index = 0; index < ring; index++)
        {
            Vector3 way = Quaternion.Euler(0f, turn + (index + UnityEngine.Random.value * 0.6f) * 360f / ring, 0f) * Vector3.forward;
            float reach = UnityEngine.Random.Range(0.75f, 1.1f) * size;
            Dust(rig.floorDust, floor + (way * 0.14f + Vector3.up * 0.025f) * Height, way * 1.35f * Height * reach,
                Height * 0.42f * size, 0.95f, 0.9f);
        }
        // Beside the body, not inside it, and thin: these stand upright.
        for (int index = 0; index < wisps; index++)
        {
            Vector3 way = Quaternion.Euler(0f, turn + (index + UnityEngine.Random.value * 0.5f) * 360f / wisps, 0f) * Vector3.forward;
            Dust(rig.dust, floor + (way * 0.42f + Vector3.up * 0.09f) * Height, (way * 0.6f + Vector3.up * 0.12f) * Height * size,
                Height * 0.24f * size, 0.9f, 0.45f);
        }
        if (lowQuality) return;
        float gravity = -Physics.gravity.y * rig.chips.main.gravityModifierMultiplier;
        for (int count = Amount(10); count > 0; count--)
        {
            Vector2 way = UnityEngine.Random.insideUnitCircle.normalized;
            float rise = Height * UnityEngine.Random.Range(0.7f, 1.5f), across = Height * UnityEngine.Random.Range(0.35f, 0.95f);
            // Gone just as they come back down to the floor.
            Emit(rig.chips, floor + new Vector3(way.x * 0.1f, 0.02f, way.y * 0.1f) * Height, new Vector3(way.x * across, rise, way.y * across),
                Height * UnityEngine.Random.Range(0.018f, 0.036f), 2f * rise / Mathf.Max(1f, gravity), ChipColor, 1f);
        }
    }

    void Dust(ParticleSystem layer, Vector3 at, Vector3 speed, float size, float seconds, float alpha) => Emit(layer, at, speed,
        size * (lowQuality ? 1.3f : 1f) /* half as many, so each covers more */ * UnityEngine.Random.Range(0.8f, 1.2f), seconds * UnityEngine.Random.Range(0.8f, 1.15f), DustColor, alpha * settings.vfxIntensity);

    void Emit(ParticleSystem system, Vector3 at, Vector3 speed, float size, float seconds, Color color, float alpha)
    {
        color *= tone;
        color.a = alpha;
        var particle = new ParticleSystem.EmitParams { position = at, velocity = speed, startSize = size, startLifetime = seconds, startColor = color };
        if (system == rig.chips) particle.rotation3D = UnityEngine.Random.insideUnitSphere * 180f;
        else particle.rotation = UnityEngine.Random.value * 360f;
        system.Emit(particle, 1);
    }

    void UpdateTrails(float phase)
    {
        bool on = false;
        if (settings.trailIntensity > 0f)
            foreach (Vector2 window in move.trail.windows) on |= phase >= window.x && phase <= window.y;
        for (int index = 0; index < rig.trails.Length; index++)
        {
            TrailRenderer trail = rig.trails[index];
            bool wanted = on && TrailPoint(move.trail.limb, index, out _);
            if (TrailPoint(move.trail.limb, index, out Vector3 at)) trail.transform.position = at;
            if (wanted == trail.emitting) continue;
            if (wanted)
            {
                // Without this the line would start where the previous one stopped.
                trail.Clear();
                Color head = TrailColor, tail = TrailColor;
                // The same line would glow in a dark mission.
                head.a = 0.35f * settings.trailIntensity * tone.maxColorComponent;
                tail.a = 0f;
                trail.startColor = head;
                trail.endColor = tail;
            }
            trail.emitting = wanted;
        }
    }

    // One line for a single limb, two for a pair.
    bool TrailPoint(SecondaryTakedowns.VfxLimb limb, int line, out Vector3 at)
    {
        at = Vector3.zero;
        int first;
        switch (limb)
        {
            case SecondaryTakedowns.VfxLimb.Feet: first = 0; break;
            case SecondaryTakedowns.VfxLimb.Knees: first = 2; break;
            case SecondaryTakedowns.VfxLimb.Hands: first = 4; break;
            default:
                if (line > 0) return false;
                at = LimbPosition(limb);
                return true;
        }
        if (line > 1) return false;
        at = striking[first + line].position;
        return true;
    }

    Vector3 LimbPosition(SecondaryTakedowns.VfxLimb limb)
    {
        switch (limb)
        {
            case SecondaryTakedowns.VfxLimb.LeftFoot: return striking[0].position;
            case SecondaryTakedowns.VfxLimb.RightFoot: return striking[1].position;
            case SecondaryTakedowns.VfxLimb.Feet: return (striking[0].position + striking[1].position) * 0.5f;
            case SecondaryTakedowns.VfxLimb.Knees: return (striking[2].position + striking[3].position) * 0.5f;
            case SecondaryTakedowns.VfxLimb.LeftHand: return striking[4].position;
            case SecondaryTakedowns.VfxLimb.RightHand: return striking[5].position;
            case SecondaryTakedowns.VfxLimb.Hands: return (striking[4].position + striking[5].position) * 0.5f;
        }
        Vector3 nearest = striking[0].position;
        float best = float.MaxValue;
        foreach (Transform limbBone in striking)
            foreach (Transform body in struck)
            {
                float distance = (limbBone.position - body.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = limbBone.position;
            }
        return nearest;
    }

    Vector3 OnFloor(Vector3 bone) => new Vector3(bone.x, Floor(bone), bone.z);

    // Bodies travel far from where they stood, so look for the floor under the bone itself.
    float Floor(Vector3 bone)
    {
        int count = Physics.RaycastNonAlloc(bone + Vector3.up * Height * 0.2f, Vector3.down, hits, Height * 5f, ~0, QueryTriggerInteraction.Ignore);
        float floor = float.MinValue;
        for (int index = 0; index < count; index++)
        {
            if (hits[index].point.y <= floor || IsCharacter(hits[index].collider)) continue;
            floor = hits[index].point.y;
        }
        return floor > float.MinValue ? floor : victim.transform.position.y;
    }

    static bool IsCharacter(Collider body) =>
        body.GetComponentInParent<NPCController>() != null || body.GetComponentInParent<PlayerScript>() != null;
}
