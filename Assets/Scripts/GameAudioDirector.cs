using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameAudioDirector : MonoBehaviour
{
    public enum Theme { Menu, Story, Missions, Boss }
    private static GameAudioDirector instance;
    public static GameAudioDirector Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<GameAudioDirector>();
            if (instance == null) instance = new GameObject("Game audio").AddComponent<GameAudioDirector>();
            return instance;
        }
    }
    private readonly Dictionary<Theme, AudioClip> musicClips = new Dictionary<Theme, AudioClip>();
    [SerializeField] private AudioSource[] music = new AudioSource[2];
    [SerializeField] private AudioSource jeepSource, impactSource, tankSource;
    [SerializeField] private AudioClip jeepClip, impactClip, tankClip;
    private Coroutine fading;
    [SerializeField] private int current;
    [SerializeField] private bool hasTheme;
    [field: SerializeField]
    public Theme CurrentTheme { get; private set; }
    public AudioClip CurrentMusicClip => music[current] != null ? music[current].clip : null;
    public bool MusicLoops => music[current] != null && music[current].loop;
    public bool EffectsPaused { get; private set; }
    public int JeepShotCount { get; private set; }
    public int ArmorHitCount { get; private set; }
    public int TankShotCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() { Instance.PlayTheme(Theme.Menu); }
    private AudioSource Source(float volume, float pan, bool loop = false)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = loop; source.volume = volume;
        source.spatialBlend = 0; source.panStereo = pan;
        return source;
    }
    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this; DontDestroyOnLoad(gameObject);
        music[0] = Source(0, 0, true); music[1] = Source(0, 0, true);
        foreach (AudioSource source in music) { source.ignoreListenerPause = true; source.priority = 32; }
        jeepSource = Source(.5f, -.2f); impactSource = Source(.4f, .2f); tankSource = Source(.62f, .25f);
        jeepClip = Resources.Load<AudioClip>("GameAudio/JeepShot");
        impactClip = Resources.Load<AudioClip>("GameAudio/ArmorHit");
        tankClip = Resources.Load<AudioClip>("GameAudio/TankShot");
    }
    private void OnEnable()
    {
        if (instance != null && instance != this) return;
        instance = this;
        if (!Application.isPlaying || !hasTheme || music[current] == null || music[current].clip == null) return;
        // Preserve the selected track when Unity recompiles scripts during Play Mode.
        if (music[1 - current] != null) music[1 - current].Stop();
        music[current].volume = CurrentTheme == Theme.Missions ? .25f : .3f;
        if (!music[current].isPlaying) music[current].Play();
    }
    public void PlayTheme(Theme theme)
    {
        if (hasTheme && CurrentTheme == theme && music[current].clip != null) return;
        if (!musicClips.TryGetValue(theme, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("GameAudio/" + theme);
            if (clip == null) { Debug.LogWarning("Missing music: " + theme); return; }
            musicClips.Add(theme, clip);
        }
        StopEffects();
        SetEffectsPaused(false);
        if (fading != null) StopCoroutine(fading);
        int old = current; current = 1 - current;
        music[current].Stop(); music[current].clip = clip; music[current].volume = 0;
        music[current].Play();
        CurrentTheme = theme; hasTheme = true;
        fading = StartCoroutine(Crossfade(music[old], music[current]));
    }
    private IEnumerator Crossfade(AudioSource old, AudioSource next)
    {
        float start = old.volume, elapsed = 0;
        float target = CurrentTheme == Theme.Missions ? .25f : .3f;
        while (elapsed < .65f)
        {
            elapsed += Time.unscaledDeltaTime;
            float blend = Mathf.Clamp01(elapsed / .65f);
            old.volume = Mathf.Lerp(start, 0, blend); next.volume = Mathf.Lerp(0, target, blend);
            yield return null;
        }
        old.Stop(); old.clip = null; next.volume = target; fading = null;
    }
    public void PlayJeepShot()
    {
        if (EffectsPaused || jeepClip == null) return;
        jeepSource.pitch = Random.Range(.96f, 1.04f); jeepSource.PlayOneShot(jeepClip); JeepShotCount++;
    }
    public void PlayArmorHit()
    {
        if (EffectsPaused || impactClip == null) return;
        impactSource.pitch = Random.Range(.94f, 1.06f); impactSource.PlayOneShot(impactClip); ArmorHitCount++;
    }
    public void PlayTankShot()
    {
        if (EffectsPaused || tankClip == null) return;
        tankSource.PlayOneShot(tankClip); TankShotCount++;
    }
    public void SetEffectsPaused(bool value)
    {
        EffectsPaused = value;
        foreach (AudioSource source in new[] { jeepSource, impactSource, tankSource })
            if (source != null) { if (value) source.Pause(); else source.UnPause(); }
    }
    public void StopEffects()
    {
        foreach (AudioSource source in new[] { jeepSource, impactSource, tankSource }) if (source != null) source.Stop();
    }
    private void OnDestroy() { if (instance == this) instance = null; }
}
