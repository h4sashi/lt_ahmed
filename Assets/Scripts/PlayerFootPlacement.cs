using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Correct locomotion on the replacement rigs without altering paired combat poses.
public sealed class PlayerFootPlacement : MonoBehaviour
{
    Animator actor;
    NavMeshAgent navigation;
    PlayerScript player;
    Transform leftFoot, rightFoot;
    Vector3[] leftSole, rightSole;

    public void Initialize(Animator animator, NavMeshAgent agent, PlayerScript owner)
    {
        actor = animator;
        navigation = agent;
        player = owner;
        if (agent == null) { enabled = false; return; }
        leftFoot = actor.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = actor.GetBoneTransform(HumanBodyBones.RightFoot);
        if (leftFoot == null || rightFoot == null) { enabled = false; return; }

        // Imported avatar sole heights omit the boots and parent scale on some
        // roster models. Cache the actual boot geometry once in foot-bone space.
        var left = new List<Vector3>();
        var right = new List<Vector3>();
        float ankleHeight = Mathf.Max(leftFoot.position.y, rightFoot.position.y) + .04f;
        var baked = new Mesh();
        foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || !skin.gameObject.activeInHierarchy) continue;
            skin.BakeMesh(baked, true);
            foreach (Vector3 vertex in baked.vertices)
            {
                Vector3 world = skin.transform.TransformPoint(vertex);
                if (world.y > ankleHeight) continue;
                if ((world - leftFoot.position).sqrMagnitude < (world - rightFoot.position).sqrMagnitude)
                    left.Add(leftFoot.InverseTransformPoint(world));
                else right.Add(rightFoot.InverseTransformPoint(world));
            }
        }
        if (Application.isPlaying) Destroy(baked);
        else DestroyImmediate(baked);
        leftSole = left.ToArray();
        rightSole = right.ToArray();
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (actor == null || navigation == null) return;
        actor.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0);
        actor.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0);
        actor.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0);
        actor.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0);
        if (!navigation.isActiveAndEnabled || !navigation.isOnNavMesh || (player != null && player.IsAttacking)) return;
        var state = actor.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Idle") && !state.IsName("Walk")) return;
        Place(AvatarIKGoal.LeftFoot, leftFoot, leftSole);
        Place(AvatarIKGoal.RightFoot, rightFoot, rightSole);
    }

    void Place(AvatarIKGoal goal, Transform foot, Vector3[] sole)
    {
        if (sole.Length == 0) return;
        Vector3 position = actor.GetIKPosition(goal);
        float scale = Mathf.Abs(navigation.transform.lossyScale.y);
        float floor = navigation.transform.position.y - navigation.baseOffset * scale;
        // Use the surface under each foot on slopes and steps, scoped to this agent.
        var probe = new Vector3(position.x, floor, position.z);
        var filter = new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask };
        if (NavMesh.SamplePosition(probe, out NavMeshHit hit, Mathf.Max(.2f, navigation.radius * scale), filter) &&
            Vector2.Distance(new Vector2(hit.position.x,hit.position.z),new Vector2(probe.x,probe.z)) < .05f)
            floor = hit.position.y;
        float lowest = float.PositiveInfinity;
        foreach (Vector3 point in sole) lowest = Mathf.Min(lowest,foot.TransformPoint(point).y);
        if (lowest >= floor) return;
        position.y += floor - lowest + .025f;
        actor.SetIKRotation(goal, actor.GetIKRotation(goal));
        actor.SetIKRotationWeight(goal, 1);
        actor.SetIKPosition(goal, position);
        actor.SetIKPositionWeight(goal, 1);
    }
}
