using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.playing && Time.timeScale > 0;
    private bool playing;
    private bool paused;
    public bool IntroPlaying { get; private set; }
    public bool IntermissionActive { get; private set; }
    public float IntermissionSeconds { get; private set; }
    [SerializeField, Min(0f)] private float intermissionDuration = 10f;
    [SerializeField, Min(1)] private int firstWaveEnemyCount = 15;
    [SerializeField, Min(1f)] private float survivalDuration = 30f;
    private readonly HashSet<Enemy> waveEnemies = new HashSet<Enemy>();
    public int SpawnedInWave { get; private set; }
    public int DefeatedInWave { get; private set; }
    public int FirstWaveEnemyCount => firstWaveEnemyCount;
    public bool CanSpawnEnemy => IsPlaying && !IntermissionActive && (CurrentRound == 2 || (CurrentRound == 1 && SpawnedInWave < firstWaveEnemyCount));
    public float RemainingSeconds { get; private set; }
    public int CurrentRound { get; private set; }
    private void Awake() { Instance = this; }
    private void OnEnable() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    public int currentEnergy;
    [SerializeField] private int energyThreshold = 3;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject gameOverMenu;
    [SerializeField] private GameObject pauseMenu;
    void Start()
    {
        currentEnergy = 0;
        VietnameseUI.ApplyToScene();
        MainMenu();
    }

    // Update is called once per frame
    void Update()
    {
        if (IntroPlaying) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (paused) ResumeGame(); else if (IsPlaying || IntermissionActive) PauseGameMenu();
            return;
        }
        if (IntermissionActive && !paused) { AdvanceIntermission(Time.unscaledDeltaTime); return; }
        if (IsPlaying) AdvanceTimer(Time.deltaTime);
    }

    public void AdvanceTimer(float elapsed)
    {
        if (!IsPlaying || CurrentRound != 2 || elapsed <= 0) return;
        RemainingSeconds = Mathf.Max(0, RemainingSeconds - elapsed);
        if (RemainingSeconds <= 0)
        {
            playing = false;
            Time.timeScale = 1;
            SceneManager.LoadSceneAsync("TankChase");
        }
    }

    public void RegisterSpawnedEnemy(Enemy enemy)
    {
        if (!IsPlaying || CurrentRound != 1 || enemy == null || SpawnedInWave >= firstWaveEnemyCount) return;
        if (waveEnemies.Add(enemy)) SpawnedInWave++;
    }

    public void NotifyEnemyDefeated(Enemy enemy)
    {
        if (CurrentRound != 1 || !waveEnemies.Remove(enemy)) return;
        DefeatedInWave++;
        if (DefeatedInWave >= firstWaveEnemyCount && SpawnedInWave >= firstWaveEnemyCount)
        {
            IntermissionActive = true;
            IntermissionSeconds = intermissionDuration;
            playing = true;
            Time.timeScale = 1;
        }
    }

    public void AdvanceIntermission(float elapsed)
    {
        if (!IntermissionActive || paused || elapsed <= 0) return;
        IntermissionSeconds = Mathf.Max(0, IntermissionSeconds - elapsed);
        if (IntermissionSeconds > 0) return;
        IntermissionActive = false;
        CurrentRound = 2;
        RemainingSeconds = Mathf.Max(1, survivalDuration);
        playing = true;
        Time.timeScale = 1;
        foreach (EnemySpawner spawner in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None)) spawner.ResetSpawnClock();
    }

    private void OnGUI()
    {
        if (!playing && !paused && !IntermissionActive) return;
        GUI.skin.font = VietnameseUI.Font;
        int seconds = Mathf.CeilToInt(RemainingSeconds);
        GUIStyle style = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        string status = CurrentRound == 1 ? $"MÀN 1 — ĐÃ HẠ: {DefeatedInWave}/{firstWaveEnemyCount}" : $"MÀN 2 — SINH TỒN: {seconds / 60:00}:{seconds % 60:00}";
        GUI.Box(new Rect(Screen.width / 2f - 185, 12, 370, 46), status, style);
        if (IntermissionActive && !paused)
        {
            GUIStyle message = new GUIStyle(style) { fontSize = 19, wordWrap = true };
            GUI.Box(new Rect(Screen.width / 2f - 270, 66, 540, 65),
                $"Màn sinh tồn bắt đầu sau {Mathf.CeilToInt(IntermissionSeconds)} giây.\nBạn vẫn có thể di chuyển và bắn.", message);
        }
    }

    public void AddEnergy()
    {
        currentEnergy += 1;
        
    }

    public void MainMenu()
    {
        IntroPlaying = false;
        IntermissionActive = false;
        playing = false;
        paused = false;
        mainMenu.SetActive(true);
        gameOverMenu.SetActive(false);
        pauseMenu.SetActive(false);
        Time.timeScale = 0f;
        GameAudioDirector.Instance.PlayTheme(GameAudioDirector.Theme.Menu);
    }

    public void GameOverMenu()
    {
        IntermissionActive = false;
        playing = false;
        paused = false;
        mainMenu.SetActive(false);
        gameOverMenu.SetActive(true);
        pauseMenu.SetActive(false);
        Time.timeScale = 0f;
    }

    public void PauseGameMenu()
    {
        if (!IsPlaying && !IntermissionActive) return;
        playing = false;
        paused = true;
        mainMenu.SetActive(false);
        gameOverMenu.SetActive(false);
        pauseMenu.SetActive(true);
        Time.timeScale = 0f;
        GameAudioDirector.Instance.SetEffectsPaused(true);
    }

    public void StartGame()
    {
        if (IntroPlaying || playing || IntermissionActive) return;
        CurrentRound = 0;
        RemainingSeconds = 0;
        SpawnedInWave = 0;
        DefeatedInWave = 0;
        waveEnemies.Clear();
        playing = false;
        paused = false;
        IntroPlaying = true;
        mainMenu.SetActive(false);
        gameOverMenu.SetActive(false);
        pauseMenu.SetActive(false);
        Time.timeScale = 0f;
        GameAudioDirector.Instance.PlayTheme(GameAudioDirector.Theme.Story);
        IntroSequence intro = GetComponent<IntroSequence>();
        if (intro == null) intro = gameObject.AddComponent<IntroSequence>();
        intro.Begin(BeginFirstWave);
    }

    private void BeginFirstWave()
    {
        if (!IntroPlaying) return;
        IntroPlaying = false;
        CurrentRound = 1;
        playing = true;
        Time.timeScale = 1f;
        GameAudioDirector.Instance.PlayTheme(GameAudioDirector.Theme.Missions);
    }

    public void ResumeGame()
    {
        if (!paused) return;
        playing = true;
        paused = false;
        mainMenu.SetActive(false);
        gameOverMenu.SetActive(false);
        pauseMenu.SetActive(false);
        Time.timeScale = 1f;
        GameAudioDirector.Instance.SetEffectsPaused(false);
    }
}
