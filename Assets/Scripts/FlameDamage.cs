using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(120)]
[RequireComponent(typeof(BoxCollider2D))]
public class FlameDamage : MonoBehaviour
{
    [SerializeField] private float damagePerTick = 3f;
    [SerializeField, Min(.02f)] private float tickInterval = 0.1f;
    [SerializeField] private CircleCollider2D arena;
    private float damageTimer;
    private BoxCollider2D damageArea;
    private readonly List<Collider2D> hits = new List<Collider2D>();
    private float width, spriteLength;

    public void ResetTicks() => damageTimer = 0f;

    private void Awake()
    {
        damageArea = GetComponent<BoxCollider2D>();
        width = damageArea.size.y;
        Sprite art = GetComponent<SpriteRenderer>().sprite;
        spriteLength = (art.rect.width - art.pivot.x) / art.pixelsPerUnit;
    }

    private void LateUpdate()
    {
        if (!arena || Time.timeScale == 0f) return;

        // KeeperMovement задаёт поворот и длину струи лучом от сопла до стены.
        float muzzle = transform.parent.localPosition.x;
        float scale = transform.localScale.x;
        transform.localPosition = Vector3.zero;
        if (scale < .001f)
        {
            // Вплотную к краю сопло может оказаться за стеной. Считаем от героя.
            Vector2 center = arena.transform.TransformPoint(arena.offset);
            Vector2 offset = (Vector2)transform.parent.parent.position - center;
            float b = Vector2.Dot(offset, transform.right);
            float radius = arena.radius * Mathf.Abs(arena.transform.lossyScale.x);
            float extent = Mathf.Max(.01f, Mathf.Sqrt(Mathf.Max(0, b*b + radius*radius - offset.sqrMagnitude)) - b);
            float inset = Mathf.Min(.8f * extent, muzzle);
            transform.localPosition = Vector3.right * (inset - muzzle);
            muzzle = inset;
            scale = (extent - inset) / spriteLength;
            transform.localScale = new Vector3(scale, 1, 1);
        }

        // Продлеваем область урона назад до героя, чтобы враг у сопла тоже получал урон.
        float before = muzzle / scale;
        damageArea.size = new Vector2(spriteLength + before, width);
        damageArea.offset = new Vector2((spriteLength - before) * .5f, 0f);
    }

    private void FixedUpdate()
    {
        damageTimer += Time.fixedDeltaTime;
        if (damageTimer + .000001f >= tickInterval)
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
            if (hit.TryGetComponent(out EnemyHealth enemy)) enemy.TakeDamage(damagePerTick);
    }
}
