using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core
{
    // 게임 전체의 소리를 내는 곳. 게임이 시작될 때 스스로 하나 만들어지고 씬이 바뀌어도 남아서,
    // 화면을 옮겨도 배경음악이 끊기지 않는다. 씬에 미리 둘 필요가 없다.
    public class GameAudio : MonoBehaviour
    {
        private const string LibraryPath = "SoundLibrary";
        private const int SfxVoices = 12;

        private static GameAudio _instance;

        private SoundLibrary _library;
        private readonly List<AudioSource> _sfxSources = new List<AudioSource>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private AudioSource _musicFrom;
        private AudioSource _musicTo;
        private float _musicFromVolume;
        private float _musicToVolume;
        private float _fade = 1f;
        private int _nextVoice;
        private MusicId _currentMusic = MusicId.None;

        public static MusicId CurrentMusic => _instance != null ? _instance._currentMusic : MusicId.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (_instance != null)
            {
                return;
            }

            var library = Resources.Load<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                return;
            }

            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameAudio>();
            _instance._library = library;
        }

        public static void Play(SoundId id)
        {
            Play(id, 1f);
        }

        // volumeScale은 같은 소리를 상황에 따라 작게 낼 때 쓴다(예: 약한 타격).
        public static void Play(SoundId id, float volumeScale)
        {
            if (_instance != null)
            {
                _instance.PlaySound(id, volumeScale);
            }
        }

        public static void PlayMusic(MusicId id)
        {
            if (_instance != null)
            {
                _instance.SwitchMusic(id);
            }
        }

        private void Awake()
        {
            for (int i = 0; i < SfxVoices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                _sfxSources.Add(source);
            }

            _musicFrom = CreateMusicSource();
            _musicTo = CreateMusicSource();
        }

        private void OnEnable()
        {
            GameAudioSettings.Changed += ApplyVolumes;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            GameAudioSettings.Changed -= ApplyVolumes;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private AudioSource CreateMusicSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            return source;
        }

        // 소리를 들을 귀(AudioListener)가 없는 씬도 있으므로, 없으면 이 오브젝트가 대신 듣는다.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var own = GetComponent<AudioListener>();
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            bool other = false;
            foreach (var listener in listeners)
            {
                if (listener != own)
                {
                    other = true;
                }
            }

            if (!other && own == null)
            {
                gameObject.AddComponent<AudioListener>();
            }
            else if (other && own != null)
            {
                Destroy(own);
            }
        }

        private void PlaySound(SoundId id, float volumeScale)
        {
            var entry = _library.FindSound(id);
            if (entry == null || entry.Clips.Count == 0 || GameAudioSettings.Muted)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (entry.MinInterval > 0f && _lastPlayed.TryGetValue(id, out float last) && now - last < entry.MinInterval)
            {
                return;
            }

            _lastPlayed[id] = now;
            var clip = entry.Clips[Random.Range(0, entry.Clips.Count)];
            if (clip == null)
            {
                return;
            }

            // 목소리(AudioSource)를 돌려 가며 써서, 여러 소리가 겹쳐도 앞 소리가 끊기지 않는다.
            var source = _sfxSources[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfxSources.Count;
            source.PlayOneShot(clip, entry.Volume * volumeScale * GameAudioSettings.SfxVolume);
        }

        private void SwitchMusic(MusicId id)
        {
            if (id == _currentMusic)
            {
                return;
            }

            _currentMusic = id;
            var entry = id != MusicId.None ? _library.FindMusic(id) : null;

            // 지금 곡을 "나가는 쪽"으로 돌리고 새 곡을 "들어오는 쪽"에서 처음부터 튼다.
            var swap = _musicFrom;
            _musicFrom = _musicTo;
            _musicTo = swap;
            _musicFromVolume = _musicFrom.isPlaying ? _musicFrom.volume : 0f;
            _musicTo.Stop();
            _musicToVolume = 0f;
            if (entry != null && entry.Clip != null)
            {
                _musicTo.clip = entry.Clip;
                _musicTo.loop = entry.Loop;
                _musicToVolume = entry.Volume;
                _musicTo.volume = 0f;
                _musicTo.Play();
            }

            _fade = 0f;
        }

        private void Update()
        {
            if (_fade >= 1f)
            {
                return;
            }

            float seconds = Mathf.Max(0.01f, _library.MusicFadeSeconds);
            _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / seconds);
            ApplyVolumes();
            if (_fade >= 1f)
            {
                _musicFrom.Stop();
            }
        }

        private void ApplyVolumes()
        {
            float master = GameAudioSettings.Muted ? 0f : GameAudioSettings.MusicVolume;
            _musicFrom.volume = _musicFromVolume * (1f - _fade) * master;
            _musicTo.volume = _musicToVolume * _fade * master;
        }
    }
}
