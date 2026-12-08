using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;
    [SerializeField, Min(0.05f)] private float contactDamageInterval = 0.5f;
    private float nextContactDamageTime;
    private bool dead;
    [SerializeField] private Image healthBar;
    [SerializeField] private GameManager gameManager;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }
    
    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    // Update is called once per frame
    void Update()
    {
        if (!GameManager.IsPlaying)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        MovePlayer();
    }
    void MovePlayer()
    {
        Vector2 playerInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        rb.linearVelocity = playerInput.normalized * moveSpeed;

        if (playerInput.x < 0)
        {
            spriteRenderer.flipX = true;
        }
        else if (playerInput.x > 0)
        {
            spriteRenderer.flipX = false;
        }

        if (playerInput != Vector2.zero)
        {
            animator.SetBool("isRun", true);
        }
        else
        {
            animator.SetBool("isRun", false);
        }
    }

    public void TakeDamage(float damage)
    {
        if (dead || !GameManager.IsPlaying || damage <= 0f) return;
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);
        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(float healValue)
    {
        if (currentHealth < maxHealth)
        {
            currentHealth += healValue;
            currentHealth = Mathf.Min(currentHealth, maxHealth);
            UpdateHealthBar();
        }
    }

    private void Die()
    {
        dead = true;
        gameManager.GameOverMenu();
    }

    public void TakeContactDamage(float damage)
    {
        if (dead || !GameManager.IsPlaying || damage <= 0f || Time.time < nextContactDamageTime) return;
        nextContactDamageTime = Time.time + contactDamageInterval;
        TakeDamage(damage);
    }

    private void UpdateHealthBar()
    {
        if (healthBar != null)
        {
            healthBar.fillAmount = currentHealth / maxHealth;
        }
    }
}
