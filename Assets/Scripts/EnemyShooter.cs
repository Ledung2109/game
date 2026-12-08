using UnityEngine;

[RequireComponent(typeof(Enemy))]
public class EnemyShooter : MonoBehaviour
{
    [SerializeField] private Transform gun;
    [SerializeField, Min(.5f)] private float shotInterval = 2.5f;
    [SerializeField, Min(.1f)] private float bulletSpeed = 3.2f;
    [SerializeField] private float bulletDamage = 8f;
    [SerializeField] private float firingRange = 12f;
    private float shotCooldown;
    private Player player;
    private Enemy enemy;
    public float ShotInterval => shotInterval;
    public float BulletSpeed => bulletSpeed;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        enemy = GetComponent<Enemy>();
        shotCooldown = Random.Range(1.2f, shotInterval);
    }
    private void Update()
    {
        if (!GameManager.IsPlaying || enemy == null || enemy.IsDead || player == null) return;
        Vector2 delta = player.transform.position - transform.position;
        if (gun != null)
        {
            Vector3 localTarget = gun.parent.InverseTransformPoint(player.transform.position) - gun.localPosition;
            gun.localScale = Vector3.one;
            gun.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(localTarget.y, localTarget.x) * Mathf.Rad2Deg);
        }
        shotCooldown -= Time.deltaTime;
        if (shotCooldown <= 0 && delta.sqrMagnitude <= firingRange * firingRange)
        {
            FireAt(player.transform.position);
            shotCooldown = shotInterval;
        }
    }
    private void FireAt(Vector2 target)
    {
        if (!GameManager.IsPlaying || (enemy != null && enemy.IsDead)) return;
        Vector2 origin = gun != null ? (Vector2)gun.position : (Vector2)transform.position;
        Vector2 direction = (target - origin).normalized;
        origin += direction * .75f;
        EnemyProjectile.Spawn(origin, direction * bulletSpeed, bulletDamage);
    }
}
