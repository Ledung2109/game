using UnityEngine;

// Short-lived line geometry: no white square particle backgrounds or new texture allocations.
public class CombatFlash : MonoBehaviour
{
    private LineRenderer[] rays;
    private Material material;
    private float age, duration;
    public static void Muzzle(Vector2 position, Vector2 direction, Transform parent)
    {
        if (direction.sqrMagnitude < .01f) direction = Vector2.right;
        Make(position, direction, parent, false);
    }
    public static void Impact(Vector2 position, Transform parent) { Make(position, Vector2.right, parent, true); }
    private static void Make(Vector2 position, Vector2 direction, Transform parent, bool impact)
    {
        GameObject obj = new GameObject(impact ? "Armor hit sparks" : "Machine gun muzzle flash");
        obj.transform.SetParent(parent); obj.transform.position = position;
        CombatFlash effect = obj.AddComponent<CombatFlash>();
        effect.duration = impact ? .12f : .055f;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        effect.material = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
        effect.material.mainTexture = Texture2D.whiteTexture;
        effect.rays = new LineRenderer[impact ? 5 : 3];
        float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        for (int i = 0; i < effect.rays.Length; i++)
        {
            GameObject ray = new GameObject("Spark"); ray.transform.SetParent(obj.transform, false);
            LineRenderer line = ray.AddComponent<LineRenderer>();
            line.sharedMaterial = effect.material; line.useWorldSpace = false; line.positionCount = 2;
            float angle = (impact ? i * 72 + 18 : heading + (i - 1) * 28) * Mathf.Deg2Rad;
            Vector3 axis = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            float length = impact ? .16f + (i % 2) * .12f : i == 1 ? .36f : .2f;
            line.SetPosition(0, axis * .02f); line.SetPosition(1, axis * length);
            line.startWidth = impact ? .04f : .075f; line.endWidth = 0;
            line.startColor = new Color(1, 1, .8f); line.endColor = new Color(1, .5f, .06f);
            line.sortingOrder = 8; effect.rays[i] = line;
        }
    }
    private void Update()
    {
        age += Time.deltaTime;
        if (age >= duration) { Destroy(gameObject); return; }
        float alpha = 1 - age / duration;
        foreach (LineRenderer ray in rays)
        {
            Color color = ray.startColor; color.a = alpha; ray.startColor = color;
            color = ray.endColor; color.a = alpha; ray.endColor = color;
        }
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
