using UnityEngine;
using System.Collections.Generic;

public class FlameDamage : MonoBehaviour
{
    [SerializeField] private float damagePerTick = 3f;
    [SerializeField] private float tickInterval = 0.1f;
    private float damageTimer = 0f;
    private BoxCollider2D damageArea;
    private List<Collider2D> hits = new List<Collider2D>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        damageArea = GetComponent<BoxCollider2D>();
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        damageTimer += Time.fixedDeltaTime;
        if (damageTimer >= tickInterval)
        {
            damageTimer -= tickInterval;
            DealDamage();
        }
    }

    private void DealDamage()
    {
        hits.Clear();
        damageArea.Overlap(hits);
        foreach (var hit in hits)
        {
            hit.TryGetComponent(out EnemyHealth enemyHealth);
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damagePerTick);
            }
        }
    }
}
