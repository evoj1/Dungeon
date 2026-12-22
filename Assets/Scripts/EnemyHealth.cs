using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float currentHealth;
    [SerializeField] private float regenRate = 3f;

    private FlameDamage source;
    public float Health => currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (currentHealth <= 0f || amount <= 0f) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (currentHealth <= 0f) gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out FlameDamage flame)) source = flame;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out FlameDamage flame) && source == flame) source = null;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (source && !source.isActiveAndEnabled) source = null;
        bool burning = source != null;
        if (!burning && currentHealth < maxHealth)
            currentHealth = Mathf.MoveTowards(currentHealth, maxHealth, regenRate * Time.deltaTime);
    }
}
