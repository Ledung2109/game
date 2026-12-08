using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TankChaseController : MonoBehaviour
{
    private class Shot { public SpriteRenderer view; public Vector2 velocity; public bool enemy; public float life = 4; }
    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Sprite> owned = new List<Sprite>();
    private readonly Dictionary<Texture2D, Material> materials = new Dictionary<Texture2D, Material>();
    private Sprite[] jeepFrames, tankFrames, jeepForegroundFrames;
    private SpriteRenderer jeep, tank, driver, jeepForeground;
    private SpriteRenderer[] roads;
    private Sprite bullet;
    private LineRenderer warning;
    private Vector2 aim;
    private float animationTime, shootDelay, bossDelay = 1.4f, charge, immunity, roadWidth;
    private bool charging, paused, finished, won;
    private const int BossMaxHealth = 1000;
    private int jeepHealth = 100, bossHealth = BossMaxHealth;
    public int JeepHealth => jeepHealth;
    public int BossHealth => bossHealth;
    public bool IsPaused => paused;

    private Sprite[] Slice(string name, int cols, int rows)
    {
        Texture2D texture = Resources.Load<Texture2D>("ChaseAssets/" + name);
        if (texture == null) throw new System.InvalidOperationException("Missing texture " + name);
        int w = texture.width / cols, h = texture.height / rows;
        Sprite[] result = new Sprite[cols * rows];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(c * w, texture.height - (r + 1) * h, w, h), new Vector2(.5f, .5f), 100);
            owned.Add(sprite); result[r * cols + c] = sprite;
        }
        return result;
    }
    private SpriteRenderer View(string name, Sprite sprite, Vector2 position, int order)
    {
        GameObject obj = new GameObject(name); obj.transform.SetParent(transform); obj.transform.position = position;
        SpriteRenderer view = obj.AddComponent<SpriteRenderer>(); view.sprite = sprite; view.sortingOrder = order;
        if (!materials.TryGetValue(sprite.texture, out Material material))
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { mainTexture = sprite.texture };
            materials.Add(sprite.texture, material);
        }
        view.sharedMaterial = material;
        return view;
    }
    private void Start()
    {
        Time.timeScale = 1;
        GameAudioDirector.Instance.StopEffects();
        GameAudioDirector.Instance.SetEffectsPaused(false);
        GameAudioDirector.Instance.PlayTheme(GameAudioDirector.Theme.Boss);
        Camera cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 5.625f; cam.transform.position = new Vector3(0, 0, -10);
        jeepFrames = Slice("Jeep", 4, 3); tankFrames = Slice("Tank", 3, 2);
        Sprite road = Slice("Road", 1, 1)[0];
        float scale = Mathf.Max(11.25f / road.bounds.size.y, 11.25f * cam.aspect / road.bounds.size.x);
        roadWidth = road.bounds.size.x * scale;
        roads = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++) { roads[i] = View("Road", road, new Vector2(i * roadWidth, 0), -10); roads[i].transform.localScale = Vector3.one * scale; }
        jeep = View("Jeep - rear facing gun", jeepFrames[0], new Vector2(-3.8f, -1.7f), 2);
        Sprite driverSprite = Slice("Driver", 1, 1)[0];
        driver = View("Main hero driving", driverSprite, Vector2.zero, 3);
        driver.transform.SetParent(jeep.transform, false);
        driver.transform.localPosition = new Vector3(-.25f, .45f, 0);
        driver.transform.localScale = Vector3.one * (1.45f / driverSprite.bounds.size.y);
        jeepForegroundFrames = new Sprite[jeepFrames.Length];
        for (int i = 0; i < jeepFrames.Length; i++)
        {
            Rect rect = jeepFrames[i].rect;
            rect.height = 144;
            jeepForegroundFrames[i] = Sprite.Create(jeepFrames[i].texture, rect, new Vector2(.5f, .5f), 100);
            owned.Add(jeepForegroundFrames[i]);
        }
        jeepForeground = View("Jeep side panel - driver occlusion", jeepForegroundFrames[0], Vector2.zero, 4);
        jeepForeground.transform.SetParent(jeep.transform, false);
        jeepForeground.transform.localPosition = new Vector3(0, -.88f, 0);
        tank = View("Tank boss", tankFrames[0], new Vector2(5, -.8f), 1); tank.transform.localScale = Vector3.one * 1.2f;
        bullet = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1); owned.Add(bullet);
        GameObject line = new GameObject("Tank aim warning"); line.transform.SetParent(transform);
        warning = line.AddComponent<LineRenderer>(); warning.material = new Material(Shader.Find("Sprites/Default"));
        warning.startColor = warning.endColor = new Color(1, .3f, .1f, .55f); warning.startWidth = warning.endWidth = .045f;
        warning.positionCount = 2; warning.sortingOrder = 4; warning.enabled = false;
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !finished)
        {
            paused = !paused; Time.timeScale = paused ? 0 : 1;
            GameAudioDirector.Instance.SetEffectsPaused(paused);
        }
        if (paused || finished) return;
        float dt = Time.deltaTime;
        float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        float y = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        Vector3 p = jeep.transform.position + (Vector3)(Vector2.ClampMagnitude(new Vector2(x, y), 1) * 4.2f * dt);
        float halfWidth = Camera.main.orthographicSize * Camera.main.aspect;
        p.x = Mathf.Clamp(p.x, -halfWidth + 1.9f, Mathf.Min(1.3f, halfWidth - 5)); p.y = Mathf.Clamp(p.y, -3.65f, -.15f); jeep.transform.position = p;
        animationTime += dt * (x < 0 ? 14 : x > 0 ? 6 : 10); int phase = Mathf.FloorToInt(animationTime);
        int jeepFrame = (y > 0 ? 4 : y < 0 ? 8 : 0) + phase % 4;
        jeep.sprite = jeepFrames[jeepFrame]; jeepForeground.sprite = jeepForegroundFrames[jeepFrame];
        driver.transform.localPosition = new Vector3(-.25f, .45f + Mathf.Sin(animationTime * 1.5f) * .015f, 0);
        tank.sprite = tankFrames[phase % tankFrames.Length];
        tank.transform.position = new Vector3(halfWidth - 3.4f, -.9f + Mathf.Sin(Time.time * .65f) * .75f, 0);
        foreach (SpriteRenderer road in roads) { road.transform.position += Vector3.right * dt * 3; if (road.transform.position.x >= roadWidth) road.transform.position -= Vector3.right * roadWidth * 2; }
        shootDelay -= dt; immunity -= dt;
        jeep.color = immunity > 0 && Mathf.FloorToInt(Time.time * 18) % 2 == 0 ? new Color(1, .4f, .4f) : Color.white;
        driver.color = jeepForeground.color = jeep.color;
        if ((Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)) && shootDelay <= 0)
        {
            Vector2 muzzle = (Vector2)jeep.transform.position + new Vector2(1.75f, 1.15f);
            Fire(muzzle, ((Vector2)tank.transform.position - muzzle).normalized * 15, false); shootDelay = .16f;
        }
        if (!charging)
        {
            bossDelay -= dt;
            if (bossDelay <= 0) { charging = true; charge = .65f; aim = jeep.transform.position; warning.enabled = true; }
        }
        else
        {
            Vector2 muzzle = (Vector2)tank.transform.position + new Vector2(-1.8f, .4f);
            warning.SetPosition(0, muzzle); warning.SetPosition(1, aim); charge -= dt;
            if (charge <= 0) { Fire(muzzle, (aim - muzzle).normalized * 7.5f, true); charging = false; warning.enabled = false; bossDelay = bossHealth <= BossMaxHealth / 2 ? .65f : 1.1f; }
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i]; shot.view.transform.position += (Vector3)(shot.velocity * dt); shot.life -= dt;
            Vector2 target = shot.enemy ? (Vector2)jeep.transform.position : (Vector2)tank.transform.position;
            Vector2 d = (Vector2)shot.view.transform.position - target;
            bool hit = Mathf.Abs(d.x) < (shot.enemy ? 1.25f : 1.8f) && Mathf.Abs(d.y) < .85f;
            if (hit)
            {
                if (shot.enemy && immunity <= 0) { jeepHealth = Mathf.Max(0, jeepHealth - 20); immunity = .7f; }
                else if (!shot.enemy)
                {
                    bossHealth = Mathf.Max(0, bossHealth - 5);
                    CombatFlash.Impact(shot.view.transform.position, transform);
                    GameAudioDirector.Instance.PlayArmorHit();
                }
            }
            if (hit || shot.life <= 0) { Destroy(shot.view.gameObject); shots.RemoveAt(i); }
        }
        if (jeepHealth <= 0 || bossHealth <= 0) { finished = true; won = bossHealth <= 0 && jeepHealth > 0; warning.enabled = false; Time.timeScale = 0; }
    }
    private void Fire(Vector2 position, Vector2 velocity, bool enemy)
    {
        if (paused || finished) return;
        if (enemy) GameAudioDirector.Instance.PlayTankShot(); else GameAudioDirector.Instance.PlayJeepShot();
        SpriteRenderer view = View(enemy ? "Tank shell" : "Machine gun bullet", bullet, position, 5);
        view.color = enemy ? new Color(1, .28f, .05f) : new Color(1, .98f, .78f);
        view.transform.localScale = enemy ? new Vector3(.35f, .15f, 1) : new Vector3(.19f, .045f, 1);
        view.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        shots.Add(new Shot { view = view, velocity = velocity, enemy = enemy });
        if (!enemy)
        {
            TrailRenderer trail = view.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = view.sharedMaterial;
            trail.time = .075f; trail.minVertexDistance = .025f;
            trail.startWidth = .065f; trail.endWidth = 0;
            trail.startColor = new Color(1, .8f, .22f, .9f); trail.endColor = new Color(1, .35f, .03f, 0);
            trail.sortingOrder = 5;
            CombatFlash.Muzzle(position, velocity.normalized, jeep.transform);
        }
    }
    private void OnGUI()
    {
        GUI.skin.font = VietnameseUI.Font;
        GUIStyle style = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(12, 12, 240, 42), $"XE JEEP: {jeepHealth}/100", style);
        GUI.Box(new Rect(Screen.width - 252, 12, 240, 42), $"XE TĂNG: {bossHealth}/{BossMaxHealth}", style);
        GUI.Box(new Rect(Screen.width / 2f - 325, Screen.height - 45, 650, 34), "WASD: né đạn | Chuột trái / Space: bắn | Esc: tạm dừng", style);
        if (!paused && !finished) return;
        float x = Screen.width / 2f - 170, y = Screen.height / 2f - 95;
        GUI.Box(new Rect(x, y, 340, 190), "");
        GUI.Label(new Rect(x, y + 15, 340, 40), finished ? (won ? "CHIẾN THẮNG!" : "XE JEEP ĐÃ BỊ PHÁ HỦY") : "TẠM DỪNG", style);
        if (GUI.Button(new Rect(x + 50, y + 65, 240, 42), finished ? "Chơi lại màn xe tăng" : "Tiếp tục"))
        {
            Time.timeScale = 1; GameAudioDirector.Instance.SetEffectsPaused(false);
            if (finished) SceneManager.LoadScene("TankChase"); else paused = false;
        }
        if (GUI.Button(new Rect(x + 50, y + 120, 240, 42), "Về menu chính")) { Time.timeScale = 1; SceneManager.LoadScene("SampleScene"); }
    }
    private void OnDestroy()
    {
        foreach (Sprite sprite in owned) if (sprite != null) Destroy(sprite);
        foreach (Material material in materials.Values) if (material != null) Destroy(material);
        if (warning != null && warning.sharedMaterial != null) Destroy(warning.sharedMaterial);
        Time.timeScale = 1;
    }
}
