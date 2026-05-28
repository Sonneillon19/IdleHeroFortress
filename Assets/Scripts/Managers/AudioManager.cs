using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Central manager responsible for handling game audio.
    ///
    /// The MVP version supports music and sound effects through two AudioSource components.
    /// Future versions may include AudioMixer, categories, pooling for SFX and adaptive music.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Volume")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 1f;

        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 1f;

        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 1f;

        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
            ApplyVolumes();
        }

        /// <summary>
        /// Plays a music clip. Music loops by default.
        /// </summary>
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Tried to play null music clip.");
                return;
            }

            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }

        /// <summary>
        /// Stops the current music track.
        /// </summary>
        public void StopMusic()
        {
            musicSource.Stop();
            musicSource.clip = null;
        }

        /// <summary>
        /// Plays a one-shot sound effect.
        /// </summary>
        public void PlaySfx(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Tried to play null SFX clip.");
                return;
            }

            sfxSource.PlayOneShot(clip, masterVolume * sfxVolume);
        }

        /// <summary>
        /// Updates master volume.
        /// </summary>
        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        /// <summary>
        /// Updates music volume.
        /// </summary>
        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        /// <summary>
        /// Updates sound effects volume.
        /// </summary>
        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        /// <summary>
        /// Applies current volume values to AudioSources.
        /// </summary>
        private void ApplyVolumes()
        {
            if (musicSource != null)
            {
                musicSource.volume = masterVolume * musicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = masterVolume * sfxVolume;
            }
        }

        /// <summary>
        /// Creates AudioSource components if they were not assigned manually.
        /// </summary>
        private void EnsureAudioSources()
        {
            if (musicSource == null)
            {
                GameObject musicObject = new GameObject("MusicSource");
                musicObject.transform.SetParent(transform);
                musicSource = musicObject.AddComponent<AudioSource>();
            }

            if (sfxSource == null)
            {
                GameObject sfxObject = new GameObject("SfxSource");
                sfxObject.transform.SetParent(transform);
                sfxSource = sfxObject.AddComponent<AudioSource>();
            }

            musicSource.playOnAwake = false;
            sfxSource.playOnAwake = false;
        }

        private void OnApplicationQuit()
        {
            Instance = null;
        }
    }
}