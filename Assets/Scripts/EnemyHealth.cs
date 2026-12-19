using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float currentHealth = 0f;
    [SerializeField] private float regenRate = 3f;
    [SerializeField] private GameObject burnEffect = null;
    [SerializeField] private GameObject regenEffect = null;
    private bool isBurning = false;
    private bool isRegenerating = false;
    private bool isDead = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    private void Die()
    {
        // Handle death logic here (e.g., play death animation, disable enemy, etc.)
        isDead = true;
        gameObject.SetActive(false); // Disable the enemy GameObject
        // You can also add additional logic for when the enemy dies, such as dropping loot or notifying other systems.
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out FlameDamage flameDamage))
        {
            isBurning = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out FlameDamage flameDamage))
        {
            isBurning = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        isRegenerating = false;
        if (!isDead && !isBurning && currentHealth < maxHealth)
        {
            currentHealth = Mathf.MoveTowards(currentHealth, maxHealth, regenRate * Time.deltaTime);
            if (currentHealth < maxHealth)
            {
                isRegenerating = true;
            }
        }
        burnEffect.SetActive(isBurning);
        regenEffect.SetActive(isRegenerating);
    }
}
