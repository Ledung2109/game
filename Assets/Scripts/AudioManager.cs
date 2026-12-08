using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource EffectAudioSource;
    [SerializeField] private AudioClip ShootClip;
    [SerializeField] private AudioClip ReLoadClip;
    [SerializeField] private AudioSource BackgroundAudioSource;
    private void Awake()
    {
        // All background tracks now belong to the persistent stage music director.
        if (BackgroundAudioSource != null)
        {
            BackgroundAudioSource.Stop();
            BackgroundAudioSource.playOnAwake = false;
        }
    }

    public void PlayShootSound()
    {
        EffectAudioSource.PlayOneShot(ShootClip);
    }

    public void PlayReloadSound()
    {
        EffectAudioSource.PlayOneShot(ReLoadClip);
    }
}
