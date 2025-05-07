using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Minimalist.Bar.Quantity;

public class ZPlayerHealth : MonoBehaviour
{
    public float currentHealth;
    private float health = 100f;
    [HideInInspector] public bool isDead = false;

    public QuantityBhv healthBhv;


    // Start is called before the first frame update
    void Start()
    {
        currentHealth = health;
    }

    private void Update()
    {
        if (isDead == true)
        {
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

            foreach (GameObject enemy in enemies)
            {
                if (enemy.GetComponent<ZEnemyController>().isActiveAndEnabled == true)
                {
                    enemy.GetComponent<ZEnemyController>().SetAnimState(1);
                    enemy.GetComponent<ZEnemyController>().enabled = false;
                }
                else
                {
                    return;
                }

            }
        }
    }
    // Update is called once per frame
    public void TakeDamage(float amount)
    {
        health -= amount;
        healthBhv.Amount -= amount;

        if (health <= 0f)
        {
            isDead = true;

            GetComponent<SideScrollController>().enabled = false;

            GetComponent<Animator>().SetBool("Death", true);

        }
    }
}
