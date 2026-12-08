using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float damage, remaining = 7f;
    private Sprite sprite;
    private Material material;
    private bool spent;
    public Vector2 Velocity => velocity;

    public static EnemyProjectile Spawn(Vector2 position, Vector2 velocity, float damage)
    {
        GameObject obj = new GameObject("Slow enemy bullet");
        obj.transform.position = position;
        EnemyProjectile bullet = obj.AddComponent<EnemyProjectile>();
        bullet.velocity = velocity; bullet.damage = damage;
        SpriteRenderer view = obj.AddComponent<SpriteRenderer>();
        bullet.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
        view.sprite = bullet.sprite;
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        bullet.material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
        view.sharedMaterial = bullet.material;
        view.color = new Color(1f, .35f, .12f);
        view.sortingLayerName = "Default"; view.sortingOrder = 100;
        // Match the player's rendering layer rather than hiding bullets under the tilemap.
        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null) view.sortingLayerID = player.GetComponent<SpriteRenderer>().sortingLayerID;
        obj.transform.localScale = new Vector3(.27f, .12f, 1);
        obj.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        Rigidbody2D body = obj.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CircleCollider2D collider = obj.AddComponent<CircleCollider2D>(); collider.isTrigger = true; collider.radius = .5f;
        return bullet;
    }
    private void Update()
    {
        if (!GameManager.IsPlaying) return;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        remaining -= Time.deltaTime;
        if (remaining <= 0) Destroy(gameObject);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || !GameManager.IsPlaying) return;
        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;
        spent = true; player.TakeDamage(damage); Destroy(gameObject);
    }
    private void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
        if (material != null) Destroy(material);
    }
}
