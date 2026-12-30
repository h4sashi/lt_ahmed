using UnityEngine;

// Retargeted humanoids have different limb proportions even at the same height.
// Finish the authored contact with a two-bone solve, after animation and body
// collision have evaluated. Navigation roots and the clip timing stay fixed.
[DisallowMultipleComponent, DefaultExecutionOrder(60)]
public sealed class TakedownContact : MonoBehaviour
{
    public static readonly string[] Pairs = {
        "Paired_Knife_Stealth_GrabFlipStab", "Paired_H2H_Stealth_GrabFlipHeadStomp",
        "Paired_H2H_Stealth_ReverseDDT", "Paired_Knife_Stealth_SpinStab", "Paired_H2H_Stealth_NeckBreak",
        "Paired_H2H_Stealth_KarateChopKO", "Paired_H2H_Stealth_SleeperChoke", "Paired_Knife_Stealth_ClavicleStabDown",
        "Paired_Knife_Stealth_NeckStab"
    };
    static readonly Vector2[] windows = {
        new Vector2(.70f,.88f), new Vector2(.78f,.84f), new Vector2(.30f,.45f), new Vector2(.50f,.60f),
        new Vector2(.32f,.55f), new Vector2(.27f,.31f), new Vector2(.16f,.78f), new Vector2(.30f,.55f), new Vector2(.30f,.55f)
    };
    public static Vector2 ContactWindow(int pair) => windows[pair];

    // Fit the neck inside the bend of the choking arm, with clearance to both
    // arm segments. A forearm midpoint alone can leave the upper arm outside
    // the hold, particularly after humanoid retargeting.
    public static Vector3 ChokeNeckPoint(Animator animator, float clearance)
        => ChokeNeckPoint(animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
            animator.GetBoneTransform(HumanBodyBones.RightLowerArm), animator.GetBoneTransform(HumanBodyBones.RightHand), clearance);

    static Vector3 ChokeNeckPoint(Transform upper, Transform elbow, Transform wrist, float clearance)
    {
        Vector3 a = (upper.position - elbow.position).normalized;
        Vector3 b = (wrist.position - elbow.position).normalized;
        Vector3 bisector = a + b;
        if (bisector.sqrMagnitude < .0001f) return (elbow.position + wrist.position) * .5f;
        float sine = Mathf.Sqrt(Mathf.Max(.01f, (1f - Vector3.Dot(a, b)) * .5f));
        float distance = Mathf.Min(clearance / sine,
            Mathf.Min(Vector3.Distance(upper.position, elbow.position), Vector3.Distance(wrist.position, elbow.position)) * .8f);
        return elbow.position + bisector.normalized * distance;
    }

    sealed class Limb
    {
        public Transform upper, lower, tip;
        Quaternion upperPose, lowerPose, tipPose;
        Quaternion upperResult, lowerResult, tipResult;
        bool applied;

        public Limb(Animator animator, HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones tipBone)
        {
            upper = animator.GetBoneTransform(upperBone);
            lower = animator.GetBoneTransform(lowerBone);
            tip = animator.GetBoneTransform(tipBone);
        }

        public bool Valid => upper != null && lower != null && tip != null;

        public float RequiredLowering(Vector3 goal)
        {
            if (!Valid) return 0;
            float reach = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, tip.position)) * .97f;
            float horizontal = Vector3.ProjectOnPlane(goal - upper.position, Vector3.up).sqrMagnitude;
            if (horizontal >= reach * reach) return 0;
            return Mathf.Max(0, upper.position.y - goal.y - Mathf.Sqrt(Mathf.Max(0, reach * reach - horizontal)));
        }

        public float AvailableLowering(Vector3 goal)
        {
            float reach = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, tip.position) - .0002f;
            Vector3 delta = goal - upper.position;
            float horizontal = Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude;
            return Mathf.Max(0, Mathf.Sqrt(Mathf.Max(0, reach * reach - horizontal)) - delta.y);
        }

        public void Restore()
        {
            if (!applied || !Valid) return;
            // Only undo our last pose if animation has not already replaced it.
            if (Quaternion.Angle(upper.localRotation, upperResult) < .01f) upper.localRotation = upperPose;
            if (Quaternion.Angle(lower.localRotation, lowerResult) < .01f) lower.localRotation = lowerPose;
            if (Quaternion.Angle(tip.localRotation, tipResult) < .01f) tip.localRotation = tipPose;
            applied = false;
        }

        public void Solve(Vector3 goal, float weight)
        {
            Restore();
            if (!Valid || weight <= 0) return;
            upperPose = upper.localRotation; lowerPose = lower.localRotation; tipPose = tip.localRotation;
            Quaternion wrist = tip.rotation;
            Vector3 origin = upper.position;
            float a = Vector3.Distance(origin, lower.position), b = Vector3.Distance(lower.position, tip.position);
            Vector3 delta = Vector3.Lerp(tip.position, goal, weight) - origin;
            if (a < .0001f || b < .0001f || delta.sqrMagnitude < .000001f) return;
            Vector3 direction = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            Vector3 bend = Vector3.ProjectOnPlane(lower.position - origin, direction);
            if (bend.sqrMagnitude < .000001f) bend = Vector3.ProjectOnPlane(upper.forward, direction);
            if (bend.sqrMagnitude < .000001f) bend = Vector3.Cross(direction, Vector3.up);
            if (bend.sqrMagnitude < .000001f) bend = Vector3.Cross(direction, Vector3.right);
            float along = (a * a + distance * distance - b * b) / (2f * distance);
            Vector3 elbow = origin + direction * along + bend.normalized * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - origin, elbow - origin) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position,
                origin + direction * distance - lower.position) * lower.rotation;
            tip.rotation = wrist;
            upperResult = upper.localRotation; lowerResult = lower.localRotation; tipResult = tip.localRotation;
            applied = true;
        }
    }

    Animator attacker, victim;
    PlayerScript owner;
    Transform target;
    Transform hips;
    Limb first, second, leftLeg, rightLeg;
    Vector3 hipsPose, hipsResult;
    bool lowered;
    Transform victimHead;
    Quaternion neckPose, neckResult;
    bool seatedHead;
    int pairIndex, attackerState, victimState;
    bool staged;
    float surface;

    public void Begin(Animator player, Animator enemy, PairedTakedown pair)
    {
        End();
        if (pair == null || pair.overrideAlignment || player == null || enemy == null || !player.isHuman || !enemy.isHuman) return;
        pairIndex = System.Array.FindIndex(Pairs, name => pair.AttackerStatePath == PairedTakedown.StatePathFor(name + "_Att"));
        if (pairIndex < 0) return;
        attacker = player; victim = enemy; owner = GetComponent<PlayerScript>();
        attackerState = Animator.StringToHash(pair.AttackerStatePath);
        victimState = Animator.StringToHash(pair.VictimStatePath);
        target = enemy.GetBoneTransform(pairIndex == 3 ? HumanBodyBones.Chest :
            pairIndex == 5 || pairIndex == 6 || pairIndex == 8 ? HumanBodyBones.Neck : HumanBodyBones.Head);
        if (target == null) { End(); return; }
        if (pairIndex == 6) victimHead = enemy.GetBoneTransform(HumanBodyBones.Head);
        var left = enemy.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = enemy.GetBoneTransform(HumanBodyBones.RightUpperArm);
        surface = left != null && right != null ? Vector3.Distance(left.position, right.position) * .22f : .04f;
        if (pairIndex == 1)
            first = new Limb(player, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        else if (pairIndex == 3 || pairIndex == 5 || pairIndex == 6 || pairIndex == 8)
            first = Arm(player, false);
        else
            first = Arm(player, true);
        if (pairIndex == 4 || pairIndex == 6) second = Arm(player, pairIndex == 6);
        if (pairIndex != 1)
        {
            hips = player.GetBoneTransform(HumanBodyBones.Hips);
            leftLeg = new Limb(player, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            rightLeg = new Limb(player, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        }
    }

    // For cutscenes that play the sleeper choke without an Animator Controller: they say themselves where the move is.
    public void BeginStagedChoke(Animator player, Animator enemy)
    {
        End();
        attacker = player; victim = enemy; pairIndex = 6; staged = true;
        target = enemy.GetBoneTransform(HumanBodyBones.Neck); victimHead = enemy.GetBoneTransform(HumanBodyBones.Head);
        surface = ChokeClearance(enemy); first = Arm(player, false); second = Arm(player, true);
        hips = player.GetBoneTransform(HumanBodyBones.Hips);
        leftLeg = new Limb(player, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        rightLeg = new Limb(player, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
    }
    public void ApplyStaged(float phase) { if (staged && target != null && first.Valid) Solve(phase); }
    public static float ChokeClearance(Animator enemy)
        => Vector3.Distance(enemy.GetBoneTransform(HumanBodyBones.LeftUpperArm).position, enemy.GetBoneTransform(HumanBodyBones.RightUpperArm).position) * .22f;

    static Limb Arm(Animator animator, bool left) => new Limb(animator,
        left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm,
        left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm,
        left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);

    // Remove last frame's solve before the Animator evaluates another pose.
    // This also prevents Write Defaults/paused states from retaining an IK pose
    // as the starting point for the next frame.
    void Update() => RestoreAnimationPose();
    public void RestoreAnimationPose() => RestorePose();

    void LateUpdate()
    {
        if (staged || owner != null && !owner.IsAttacking) return;
        // A paused Animator can resample its frozen pose. Reapply the same solve
        // without accumulating it, so pausing also freezes the visible contact.
        Apply();
    }

    public void Apply()
    {
        if (attacker == null || victim == null || !attacker.isActiveAndEnabled || !victim.isActiveAndEnabled ||
            target == null || first == null || !first.Valid) return;
        var state = attacker.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != attackerState || victim.GetCurrentAnimatorStateInfo(0).fullPathHash != victimState) return;
        Solve(state.normalizedTime);
    }

    void Solve(float phase)
    {
        RestorePose();
        Vector2 window = windows[pairIndex];
        float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(window.x - .08f, window.x, phase)) *
            (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(window.y, window.y + .10f, phase)));
        Vector3 contact = pairIndex == 6 ? ChokeNeckPoint(first.upper, first.lower, first.tip, surface) : second != null && second.Valid ? (first.tip.position + second.tip.position) * .5f : first.tip.position;
        Vector3 normal = pairIndex == 1 ? Vector3.up : (contact - target.position).normalized;
        Vector3 goal = pairIndex == 6 ? target.position : target.position + normal * surface;
        Vector3 correction = goal - contact;
        Vector3 firstGoal = first.tip.position + correction;
        Vector3 secondGoal = second != null && second.Valid ? second.tip.position + correction : Vector3.zero;
        if (hips != null && leftLeg.Valid && rightLeg.Valid && weight > 0)
        {
            // Let a taller attacker bend into a low contact instead of stretching
            // an arm. Preserve both authored foot positions and orientations.
            float drop = Mathf.Max(first.RequiredLowering(firstGoal), second != null ? second.RequiredLowering(secondGoal) : 0);
            // A choke needs the forearm at throat height. Reach alone can be
            // satisfied by pulling the wrist down while leaving the elbow high.
            if (pairIndex == 6) drop = Mathf.Max(drop, contact.y - goal.y);
            drop = Mathf.Min(drop, CharacterVisualScale.GameplayHeight * .28f,
                leftLeg.AvailableLowering(leftLeg.tip.position), rightLeg.AvailableLowering(rightLeg.tip.position)) * weight;
            if (drop > .0001f)
            {
                Vector3 leftFoot = leftLeg.tip.position, rightFoot = rightLeg.tip.position;
                hipsPose = hips.localPosition;
                hips.position -= Vector3.up * drop;
                hipsResult = hips.localPosition; lowered = true;
                leftLeg.Solve(leftFoot, 1); rightLeg.Solve(rightFoot, 1);
            }
        }
        first.Solve(firstGoal, weight);
        if (pairIndex == 6)
        {
            // Close both sides of the authored arm bend around the neck.
            for (int iteration = 0; iteration < 6; iteration++)
            {
                Vector3 error = goal - ChokeNeckPoint(first.upper, first.lower, first.tip, surface);
                first.Solve(first.tip.position + error * 1.5f, weight);
            }
        }
        // Close the supporting hand on the choking wrist. Retargeted arm
        // proportions can otherwise leave the two hands visibly separated.
        if (pairIndex == 6 && second != null && second.Valid)
            secondGoal = first.tip.position - (first.tip.position - first.lower.position).normalized * surface * .85f;
        if (second != null && second.Valid) second.Solve(secondGoal, weight);
        if (pairIndex == 6) SeatChokeHead(phase);
    }

    static float Ease(float from, float to, float phase)
    {
        float t = Mathf.InverseLerp(from, to, phase);
        return t * t * t * (t * (t * 6f - 15f) + 10f);
    }

    void SeatChokeHead(float phase)
    {
        if (victimHead == null || second == null || !second.Valid) return;
        // Ease the head into the last squeeze, then return it to the authored
        // fall before the victim leaves the arms. The torso remains a stable
        // reference while the choking shoulder turns to release the hold.
        float weight = Ease(.58f, .74f, phase) * (1f - Ease(.80f, .86f, phase));
        if (weight <= 0f) return;
        Vector3 axis = victimHead.position-target.position;
        Vector3 chest = (first.upper.position+second.upper.position) * .5f;
        Vector3 inward = Vector3.ProjectOnPlane(chest-target.position, attacker.transform.up);
        if (axis.sqrMagnitude < .000001f || inward.sqrMagnitude < .000001f) return;
        Vector3 direction = axis.normalized + inward.normalized * .6f;
        Quaternion rotation = Quaternion.FromToRotation(axis, direction);
        rotation = Quaternion.RotateTowards(Quaternion.identity, rotation, 30f);
        neckPose = target.localRotation;
        target.rotation = (Quaternion.Slerp(Quaternion.identity, rotation, weight) * target.rotation).normalized;
        neckResult = target.localRotation; seatedHead = true;
    }

    public void End()
    {
        RestorePose(); staged = false;
        attacker = victim = null; target = hips = victimHead = null; first = second = leftLeg = rightLeg = null;
    }

    void RestorePose()
    {
        first?.Restore(); second?.Restore(); leftLeg?.Restore(); rightLeg?.Restore();
        if (seatedHead && target != null && Unchanged(target.localRotation, neckResult))
            target.localRotation = neckPose;
        seatedHead = false;
        if (lowered && hips != null && Vector3.Distance(hips.localPosition, hipsResult) < .0001f)
            hips.localPosition = hipsPose;
        lowered = false;
    }

    void OnDisable() => End();

    static bool Unchanged(Quaternion a, Quaternion b)
    {
        // Compare components so round-off in Angle(q, q) cannot prevent a
        // paused pose from being restored before the next solve.
        float sign = Quaternion.Dot(a, b) < 0f ? -1f : 1f;
        return Mathf.Abs(a.x-b.x*sign) < .00001f && Mathf.Abs(a.y-b.y*sign) < .00001f &&
            Mathf.Abs(a.z-b.z*sign) < .00001f && Mathf.Abs(a.w-b.w*sign) < .00001f;
    }
}
