using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run with Unity -batchmode -executeMethod ChaseSmokeCheck.Run (without -quit).
public static class ChaseSmokeCheck
{
    [InitializeOnLoadMethod]
    private static void RestoreAfterReload()
    {
        if (!SessionState.GetBool("ChaseSmokeRunning", false)) return;
        priorEnabled = SessionState.GetBool("ChaseSmokePriorEnabled", false);
        priorOptions = (EnterPlayModeOptions)SessionState.GetInt("ChaseSmokePriorOptions", 0);
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += Tick;
    }
    private static int stage;
    private static double deadline, next;
    private static bool priorEnabled;
    private static EnterPlayModeOptions priorOptions;
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static object Field(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
    private static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Flags).Invoke(target, args);
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); Debug.Log("CHECK_OK: " + message); }

    public static void Run()
    {
        priorEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        priorOptions = EditorSettings.enterPlayModeOptions;
        SessionState.SetBool("ChaseSmokeRunning", true);
        SessionState.SetBool("ChaseSmokePriorEnabled", priorEnabled);
        SessionState.SetInt("ChaseSmokePriorOptions", (int)priorOptions);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        deadline = EditorApplication.timeSinceStartup + 90;
        stage = 0;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Smoke test timeout");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (stage == 0) { next = EditorApplication.timeSinceStartup + 1; stage = 1; return; }
            if (EditorApplication.timeSinceStartup < next) return;
            if (stage == 1)
            {
                GameManager manager = GameManager.Instance;
                Debug.Log("SMOKE_MENU_STATE: scene=" + SceneManager.GetActiveScene().name + " manager=" + (manager != null) + " playing=" + GameManager.IsPlaying);
                Check(manager != null && !GameManager.IsPlaying, "Menu blocks gameplay");
                GameAudioDirector audio = GameAudioDirector.Instance;
                Check(audio.CurrentTheme == GameAudioDirector.Theme.Menu && audio.CurrentMusicClip != null && audio.CurrentMusicClip.name == "Menu" && audio.MusicLoops, "Menu loops Fate of a Generation");
                manager.StartGame();
                Check(audio.CurrentTheme == GameAudioDirector.Theme.Story && audio.CurrentMusicClip.name == "Story", "Story switches to Victory at a Cost");
                IntroSequence intro = manager.GetComponent<IntroSequence>();
                Check(manager.IntroPlaying && !GameManager.IsPlaying && intro != null && intro.IsActive, "Play opens story before combat");
                Check(intro.PageCount == 5 && ((UnityEngine.UI.RawImage)Field(intro, "picture")).texture != null, "Story has five narrated pages with artwork");
                intro.Tick(.5f);
                Check(((TMPro.TMP_Text)Field(intro, "narration")).maxVisibleCharacters > 0, "Story typewriter advances while game time is paused");
                for (int page = 0; page < intro.PageCount; page++) { intro.Advance(); intro.Advance(); }
                Check(!manager.IntroPlaying && !intro.IsActive && GameManager.IsPlaying, "Finishing story starts combat once");
                manager.MainMenu(); manager.StartGame(); intro.Skip(); intro.Skip();
                Check(GameManager.IsPlaying && manager.CurrentRound == 1, "Skip story also starts stage 1 exactly once");
                Check(audio.CurrentTheme == GameAudioDirector.Theme.Missions && audio.CurrentMusicClip.name == "Missions", "First mission switches to Engines of War");
                AudioClip missionMusic = audio.CurrentMusicClip;
                VietnameseUI.TextFont.TryAddCharacters("Chiến thắng! Chơi lại màn xe tăng. Về menu chính. Tạm dừng. Né đạn.");
                Check(VietnameseUI.TextFont.HasCharacter('ế') && VietnameseUI.TextFont.HasCharacter('ắ') && VietnameseUI.TextFont.HasCharacter('ề'), "Vietnamese font includes required accented glyphs");
                Check(manager.CurrentRound == 1 && manager.SpawnedInWave == 0, "Stage 1 begins with a 15-enemy quota");
                Player player = UnityEngine.Object.FindFirstObjectByType<Player>();
                float before = (float)Field(player, "currentHealth");
                player.TakeContactDamage(10); player.TakeContactDamage(10);
                Check((float)Field(player, "currentHealth") == before - 10, "Overlapping contact damage shares cooldown");
                Set(player, "nextContactDamageTime", Time.time - 1);
                player.TakeContactDamage(1);
                Check((float)Field(player, "currentHealth") == before - 11, "Contact damage resumes after cooldown");
                manager.PauseGameMenu();
                float timer = manager.RemainingSeconds;
                manager.AdvanceTimer(60); player.TakeDamage(50);
                Check(!GameManager.IsPlaying && manager.RemainingSeconds == timer && (float)Field(player, "currentHealth") == before - 11, "Pause freezes countdown and damage");
                Gun gun = UnityEngine.Object.FindFirstObjectByType<Gun>();
                int ammo = gun.currentAmmo; Call(gun, "Update");
                Check(gun.currentAmmo == ammo, "Gun update is blocked while paused");
                manager.ResumeGame();
                EnemySpawner spawner = UnityEngine.Object.FindAnyObjectByType<EnemySpawner>();
                Enemy[] wave = new Enemy[15];
                for (int i = 0; i < wave.Length; i++) { wave[i] = spawner.SpawnNextEnemy(); Check(wave[i] != null, "Wave enemy spawned " + (i + 1)); }
                Check(manager.SpawnedInWave == 15 && spawner.SpawnNextEnemy() == null, "Wave is capped at exactly 15 enemies");
                manager.AdvanceTimer(900);
                Check(manager.CurrentRound == 1, "Stage 1 waits for defeats rather than a timer");
                for (int i = 0; i < 14; i++) wave[i].TakeDamage(10000);
                Check(manager.CurrentRound == 1 && manager.DefeatedInWave == 14, "Stage 2 does not start before final wave enemy dies");
                wave[0].TakeDamage(10000);
                Check(manager.DefeatedInWave == 14, "Duplicate death does not increase wave progress");
                wave[14].TakeDamage(10000);
                Check(manager.IntermissionActive && GameManager.IsPlaying && Time.timeScale == 1 && manager.IntermissionSeconds == 10, "Player controls remain live during the 10-second intermission");
                Check(audio.CurrentMusicClip == missionMusic, "Mission music continues across the intermission without restarting");
                Check(spawner.SpawnNextEnemy() == null, "Intermission blocks new enemies");
                manager.AdvanceIntermission(9);
                Check(manager.CurrentRound == 1 && manager.IntermissionSeconds == 1, "Stage 2 does not start before all 10 seconds pass");
                manager.PauseGameMenu(); manager.AdvanceIntermission(50);
                Check(manager.IntermissionSeconds == 1, "Pause freezes intermission countdown");
                manager.ResumeGame(); manager.AdvanceIntermission(1);
                Check(!manager.IntermissionActive && GameManager.IsPlaying && manager.CurrentRound == 2 && manager.RemainingSeconds == 30, "Stage 2 starts after exactly 10 seconds");
                Check(audio.CurrentMusicClip == missionMusic && audio.CurrentTheme == GameAudioDirector.Theme.Missions, "Second mission keeps Engines of War");
                int beforeSurvivalSpawn = spawner.TotalSpawned;
                Call(spawner, "Update");
                Check(spawner.TotalSpawned == beforeSurvivalSpawn + 1, "Survival spawning begins immediately after the 10-second countdown");
                Enemy survivor = spawner.SpawnNextEnemy();
                Check(survivor != null && manager.SpawnedInWave == 15, "Survival continues spawning without changing wave quota");
                foreach (string name in new[] { "BasicEnemy", "HealthEnemy" })
                {
                    GameObject armed = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab");
                    Check(armed.GetComponent<EnemyShooter>() != null, name + " prefab has shooting enabled");
                }
                GameObject shooterObject = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicEnemy.prefab"));
                shooterObject.transform.position = player.transform.position + Vector3.right * 8;
                EnemyShooter shooter = shooterObject.GetComponent<EnemyShooter>(); Call(shooter, "Start");
                Check(shooter.ShotInterval >= 2.5f && shooter.BulletSpeed <= 3.2f, "Armed enemies use slow rate and slow projectiles");
                Call(shooter, "FireAt", (Vector2)player.transform.position);
                EnemyProjectile projectile = UnityEngine.Object.FindAnyObjectByType<EnemyProjectile>();
                Check(projectile != null && Mathf.Abs(projectile.Velocity.magnitude - 3.2f) < .01f, "Enemy launches a real slow projectile");
                float health = (float)Field(player, "currentHealth");
                Call(projectile, "OnTriggerEnter2D", player.GetComponent<Collider2D>());
                Call(projectile, "OnTriggerEnter2D", player.GetComponent<Collider2D>());
                Check((float)Field(player, "currentHealth") == health - 8, "Enemy bullet deals damage only once");
                manager.PauseGameMenu();
                int countBefore = UnityEngine.Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length;
                Call(shooter, "FireAt", (Vector2)player.transform.position);
                Check(UnityEngine.Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length == countBefore && spawner.SpawnNextEnemy() == null, "Pause blocks enemy shots and spawning");
                manager.ResumeGame();
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ExplosionEnemy.prefab");
                ExplosionEnemy enemy = UnityEngine.Object.Instantiate(prefab).GetComponent<ExplosionEnemy>();
                int blasts = UnityEngine.Object.FindObjectsByType<Explosion>(FindObjectsSortMode.None).Length;
                Call(enemy, "Die"); Call(enemy, "Die");
                Check(UnityEngine.Object.FindObjectsByType<Explosion>(FindObjectsSortMode.None).Length == blasts + 1, "Explosion enemy detonates exactly once");
                foreach (Collider2D collider in enemy.GetComponentsInChildren<Collider2D>()) Check(!collider.enabled, "Detonation disables collider immediately");
                manager.AdvanceTimer(29);
                Check(manager.RemainingSeconds == 1 && manager.CurrentRound == 2, "Survival has not ended at 29 seconds");
                manager.PauseGameMenu(); manager.AdvanceTimer(30);
                Check(manager.RemainingSeconds == 1, "Survival timer freezes during pause");
                manager.ResumeGame(); manager.AdvanceTimer(1); stage = 2; next = EditorApplication.timeSinceStartup + 1;
            }
            else if (stage == 2)
            {
                if (SceneManager.GetActiveScene().name != "TankChase") return;
                TankChaseController chase = UnityEngine.Object.FindFirstObjectByType<TankChaseController>();
                Check(chase != null && chase.JeepHealth == 100 && chase.BossHealth == 1000, "30-second survival loads boss with 1000 HP");
                GameAudioDirector audio = GameAudioDirector.Instance;
                Check(audio.CurrentTheme == GameAudioDirector.Theme.Boss && audio.CurrentMusicClip != null && audio.CurrentMusicClip.name == "Boss" && audio.MusicLoops, "Boss scene loops nhacnen");
                Check(UnityEngine.Object.FindObjectsByType<GameAudioDirector>(FindObjectsSortMode.None).Length == 1, "One audio director survives scene transitions without duplicate music");
                SpriteRenderer driver = (SpriteRenderer)Field(chase, "driver");
                Check(driver != null && driver.sprite != null && driver.name.Contains("Main hero"), "Main hero is seated in the jeep");
                Check(((Sprite[])Field(chase, "jeepFrames")).Length == 12 && ((Sprite[])Field(chase, "tankFrames")).Length == 6, "All steering and tank animation frames load");
                SpriteRenderer jeep = (SpriteRenderer)Field(chase, "jeep"), tank = (SpriteRenderer)Field(chase, "tank");
                int tankSounds = audio.TankShotCount, jeepSounds = audio.JeepShotCount, hits = audio.ArmorHitCount;
                Call(chase, "Fire", (Vector2)jeep.transform.position, Vector2.zero, true); Call(chase, "Update");
                Check(chase.JeepHealth == 80, "Tank shell damages jeep");
                Check(audio.TankShotCount == tankSounds + 1, "Tank plays a whoosh once per shell fired");
                Call(chase, "Fire", (Vector2)jeep.transform.position, Vector2.zero, true); Call(chase, "Update");
                Check(chase.JeepHealth == 80, "Jeep hit cooldown blocks duplicate damage");
                Call(chase, "Fire", (Vector2)tank.transform.position, Vector2.zero, false); Call(chase, "Update");
                Check(chase.BossHealth == 995, "Rear gun bullets damage boss");
                Check(audio.JeepShotCount == jeepSounds + 1 && audio.ArmorHitCount == hits + 1, "Jeep gunfire and armor-hit sounds fire at the matching events");
                Check(UnityEngine.Object.FindAnyObjectByType<CombatFlash>() != null, "Gunfire produces muzzle flash and impact sparks");
                Set(chase, "paused", true); Time.timeScale = 0;
                int pausedShotCount = audio.JeepShotCount;
                Call(chase, "Fire", (Vector2)tank.transform.position, Vector2.zero, false); Call(chase, "Update");
                Check(chase.BossHealth == 995, "Paused boss scene stops projectile simulation");
                Check(audio.JeepShotCount == pausedShotCount, "Paused boss cannot emit gunshot audio");
                Set(chase, "paused", false); Time.timeScale = 1;
                Set(chase, "bossHealth", 5);
                Call(chase, "Fire", (Vector2)tank.transform.position, Vector2.zero, false); Call(chase, "Update");
                Check(chase.BossHealth == 0 && audio.CurrentTheme == GameAudioDirector.Theme.Boss, "Boss music continues through the victory screen");
                stage = 3; next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 3) Finish(0);
        }
        catch (Exception error) { Debug.LogError(error.ToString()); Finish(1); }
    }
    private static void Finish(int code)
    {
        SessionState.SetBool("ChaseSmokeRunning", false);
        EditorApplication.update -= Tick;
        EditorSettings.enterPlayModeOptionsEnabled = priorEnabled;
        EditorSettings.enterPlayModeOptions = priorOptions;
        Debug.Log(code == 0 ? "CHASE_SMOKE_OK" : "CHASE_SMOKE_FAILED");
        EditorApplication.Exit(code);
    }
}
