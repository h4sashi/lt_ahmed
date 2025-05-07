using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(Animator))]
[RequireComponent(typeof(ZEnemyHealth))]
public class ZEnemyController : MonoBehaviour
{
    public Transform targetPlayer;
    public float stopDistance = 2f;

    private NavMeshAgent agent;
    private Animator animator;
    private bool isDead = false;

    public ZEnemyPunch zEnemyPunch;

    //    public ZCollectibleSpawner collectibleSpawner;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (targetPlayer == null && GameObject.FindWithTag("Player") != null)
        {
            targetPlayer = GameObject.FindWithTag("Player").transform;
        }

        SetAnimState(0); // Start idle
    }

    void Update()
    {
        if (isDead || targetPlayer == null) return;

        float distance = Vector3.Distance(transform.position, targetPlayer.position);

        if (distance > stopDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(targetPlayer.position);
            SetAnimState(1); // Run
        }
        else
        {
            agent.isStopped = true;
            SetAnimState(2); // Attack
        }
    }

#region Animation State 
    //Animation State
    public void EnablePunch()
    {
        zEnemyPunch.EnablePunchCollider();
    }

    public void DisablePunch()
    {
        zEnemyPunch.DisablePunchCollider();
    }

#endregion


    public void Die()
    {
        if (isDead) return;
        isDead = true;

        agent.isStopped = true;
        SetAnimState(3); // Death
        GetComponent<CapsuleCollider>().enabled = false;
        this.enabled = false;
    }

    public void SetAnimState(int state)
    {
        if (animator != null)
            animator.SetFloat("Blend", state);
    }

    public bool IsDead()
    {
        return isDead;
    }

}
