    using UnityEngine;
    using UnityEngine.UI;

public abstract class Enemy : MonoBehaviour  
{
    [SerializeField] protected float EnemyMoveSpeed = 1f;
    protected Player player;
    [SerializeField] protected float maxHealth = 50f;
    protected float currentHealth;
    [SerializeField] private Image healthBar;
    [SerializeField] protected float EnterDamage = 10f;
    [SerializeField] protected float StayDamage = 1f;
    private bool dead;
    public bool IsDead => dead;

    protected virtual void Start()
    {
        player = FindObjectOfType<Player>();
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    protected virtual void Update()
    {
        MoveToPlayer();
    }

    protected void MoveToPlayer()
    {
        if (player != null)
        {
            transform.position = Vector2.MoveTowards(transform.position, player.transform.position, EnemyMoveSpeed * Time.deltaTime);
            FlipEnemy();
        }
    }

    protected void FlipEnemy()
    {
        if (player != null)
        {
            transform.localScale = new Vector3(player.transform.position.x < transform.position.x ? -1 : 1, 1, 1);  
        }
    }

    public virtual void TakeDamage(float damage)
    {
        if (dead || damage <= 0f) return;
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);
        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }
  
    protected virtual void Die()
    {
        if (dead) return;
        dead = true;
        if (GameManager.Instance != null) GameManager.Instance.NotifyEnemyDefeated(this);
        Destroy(gameObject);
    }

    protected void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.fillAmount = currentHealth / maxHealth;
        }
    }
}
