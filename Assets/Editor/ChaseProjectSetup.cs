using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChaseProjectSetup
{
    public static void CaptureStoryPreview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject cameraObject = new GameObject("Preview camera", typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 5.625f;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        RenderTexture target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
        IntroSequence intro = new GameObject("Story preview", typeof(IntroSequence)).GetComponent<IntroSequence>();
        intro.Begin(() => { });
        Canvas canvas = intro.GetComponentInChildren<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        for (int i = 0; i < intro.PageCount; i++)
        {
            typeof(IntroSequence).GetMethod("ShowPage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(intro, new object[] { i });
            intro.Tick(.5f); intro.Advance(); intro.Tick(0);
            Canvas.ForceUpdateCanvases();
            foreach (TMPro.TMP_Text text in intro.GetComponentsInChildren<TMPro.TMP_Text>()) text.ForceMeshUpdate();
            camera.Render(); RenderTexture.active = target;
            Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            System.IO.File.WriteAllBytes("C:/Users/Le Minh Dung/Documents/Codex/2026-10-15/du/outputs/intro_scene_" + (i + 1) + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
        RenderTexture.active = null; camera.targetTexture = null; Object.DestroyImmediate(target);
        Debug.Log("STORY_PREVIEW_OK");
    }
    public static void UpgradeCombat()
    {
        string driverPath = "Assets/Resources/ChaseAssets/Driver.png";
        TextureImporter importer = AssetImporter.GetAtPath(driverPath) as TextureImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true; importer.SaveAndReimport();
        foreach (string name in new[] { "BasicEnemy", "HealthEnemy" })
        {
            string path = "Assets/Prefabs/" + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                EnemyShooter shooter = root.GetComponent<EnemyShooter>();
                if (shooter == null) shooter = root.AddComponent<EnemyShooter>();
                SerializedObject serialized = new SerializedObject(shooter);
                serialized.FindProperty("gun").objectReferenceValue = root.transform.Find(name == "BasicEnemy" ? "M4s" : "Scout");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("COMBAT_UPGRADE_OK");
    }
    public static void CapturePreview()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/TankChase.unity");
        Camera camera = Camera.main;
        RenderTexture target = new RenderTexture(1280, 720, 24);
        camera.targetTexture = target;
        TankChaseController controller = Object.FindAnyObjectByType<TankChaseController>();
        typeof(TankChaseController).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(controller, null);
        SpriteRenderer jeep = (SpriteRenderer)typeof(TankChaseController).GetField("jeep", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(controller);
        Vector2 muzzle = (Vector2)jeep.transform.position + new Vector2(1.75f, 1.15f);
        typeof(TankChaseController).GetMethod("Fire", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(controller, new object[] { muzzle, Vector2.right * 15, false });
        CombatFlash.Impact(new Vector2(3.3f, -1), controller.transform);
        foreach (TrailRenderer trail in controller.GetComponentsInChildren<TrailRenderer>())
        {
            trail.transform.position += Vector3.right * 2;
            trail.AddPosition(trail.transform.position - Vector3.right * .7f);
            trail.AddPosition(trail.transform.position);
        }
        camera.Render();
        RenderTexture.active = target;
        Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
        System.IO.File.WriteAllBytes("C:/Users/Le Minh Dung/Documents/Codex/2026-10-15/du/outputs/tank_chase_scene_preview.png", image.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = null;
        Object.DestroyImmediate(image); Object.DestroyImmediate(target);
        Debug.Log("CHASE_PREVIEW_OK");
    }
    [MenuItem("Tools/Vietnam Game/Build Tank Chase Scene")]
    public static void Create()
    {
        foreach (string name in new[] { "Jeep", "Tank", "Road", "Driver" })
        {
            string path = "Assets/Resources/ChaseAssets/" + name + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = name != "Road";
            importer.SaveAndReimport();
        }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        camera.GetComponent<Camera>().orthographic = true;
        camera.GetComponent<Camera>().orthographicSize = 5.625f;
        camera.transform.position = new Vector3(0, 0, -10);
        new GameObject("Tank Chase", typeof(TankChaseController));
        const string scenePath = "Assets/Scenes/TankChase.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == scenePath);
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("CHASE_SETUP_OK: TankChase scene and textures configured.");
    }
}
