using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Plays background music and sound effects. Created automatically before the first scene loads
    /// and kept across scene loads, so no scene has to contain it.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const string SfxFolder = "Audio/Sfx";
        private const string MusicPath = "Audio/Music/game_music";
        private const string MusicVolumeKey = "audio.musicVolume";
        private const string SfxVolumeKey = "audio.sfxVolume";
        private const float PitchJitter = 0.06f;
        // Fast training runs the game many times faster; sound would only be noise there.
        private const float MaxTimeScaleForSfx = 1.5f;

        public static AudioManager Instance { get; private set; }

        private readonly Dictionary<SoundId, AudioClip[]> _clips = new Dictionary<SoundId, AudioClip[]>();
        private AudioSource _music;
        private AudioSource _sfx;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool Muted { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();
            go.AddComponent<GameAudioEvents>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 0.5f);
            SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
            ApplyVolumes();

            LoadClips();
            _music.clip = Resources.Load<AudioClip>(MusicPath);
            if (_music.clip != null) _music.Play();
            else Debug.LogWarning($"[Audio] Music not found at Resources/{MusicPath}.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(SoundId id)
        {
            if (Muted || Time.timeScale > MaxTimeScaleForSfx) return;
            if (!_clips.TryGetValue(id, out AudioClip[] variants) || variants.Length == 0) return;

            AudioClip clip = variants[UnityEngine.Random.Range(0, variants.Length)];
            _sfx.pitch = 1f + UnityEngine.Random.Range(-PitchJitter, PitchJitter);
            _sfx.PlayOneShot(clip);
        }

        /// <summary>0..1, saved between sessions. For the pause menu's volume slider.</summary>
        public void SetMusicVolume(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            ApplyVolumes();
        }

        /// <summary>0..1, saved between sessions. For the pause menu's volume slider.</summary>
        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
            ApplyVolumes();
        }

        /// <summary>Silences everything (e.g. in the training scene).</summary>
        public void SetMuted(bool muted)
        {
            Muted = muted;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            _music.volume = Muted ? 0f : MusicVolume;
            _sfx.volume = Muted ? 0f : SfxVolume;
        }

        private void LoadClips()
        {
            var grouped = new Dictionary<SoundId, List<AudioClip>>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>(SfxFolder))
            {
                if (!TryParseId(clip.name, out SoundId id))
                {
                    Debug.LogWarning($"[Audio] '{clip.name}' does not match any SoundId, skipped.");
                    continue;
                }
                if (!grouped.TryGetValue(id, out List<AudioClip> list))
                    grouped[id] = list = new List<AudioClip>();
                list.Add(clip);
            }

            foreach (KeyValuePair<SoundId, List<AudioClip>> pair in grouped)
                _clips[pair.Key] = pair.Value.ToArray();

            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
                if (!_clips.ContainsKey(id)) Debug.LogWarning($"[Audio] No clip for {id}.");
        }

        /// <summary>"round_end_2" → RoundEnd.</summary>
        public static bool TryParseId(string clipName, out SoundId id)
        {
            int cut = clipName.LastIndexOf('_');
            string baseName = cut > 0 && int.TryParse(clipName.Substring(cut + 1), out _)
                ? clipName.Substring(0, cut)
                : clipName;

            var pascal = new StringBuilder(baseName.Length);
            bool upper = true;
            foreach (char c in baseName)
            {
                if (c == '_') { upper = true; continue; }
                pascal.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            return Enum.TryParse(pascal.ToString(), out id);
        }
    }
}
