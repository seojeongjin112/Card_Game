using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    // 소리 이름(SoundId, MusicId)마다 어떤 파일을 어떤 크기로 낼지 모아 둔 데이터.
    // 파일을 바꾸거나 음량을 맞출 때 코드를 고치지 않고 이 에셋만 고친다.
    [CreateAssetMenu(menuName = "Rune Duel/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class SoundEntry
        {
            [SerializeField] private SoundId _id;

            // 여러 개면 낼 때마다 하나를 고른다(카드 분배·뒤집기처럼 같은 소리가 반복될 때 단조롭지 않게).
            [SerializeField] private AudioClip[] _clips = new AudioClip[0];
            [SerializeField, Range(0f, 1f)] private float _volume = 1f;

            // 이 간격보다 빨리 다시 부르면 무시한다(마우스오버처럼 연달아 불리는 소리가 겹쳐 지저분해지지 않게).
            [SerializeField] private float _minInterval;

            public SoundEntry(SoundId id, AudioClip[] clips, float volume, float minInterval)
            {
                _id = id;
                _clips = clips;
                _volume = volume;
                _minInterval = minInterval;
            }

            public SoundId Id => _id;
            public IReadOnlyList<AudioClip> Clips => _clips;
            public float Volume => _volume;
            public float MinInterval => _minInterval;
        }

        [Serializable]
        public sealed class MusicEntry
        {
            [SerializeField] private MusicId _id;
            [SerializeField] private AudioClip _clip;
            [SerializeField, Range(0f, 1f)] private float _volume = 1f;
            [SerializeField] private bool _loop = true;

            public MusicEntry(MusicId id, AudioClip clip, float volume, bool loop)
            {
                _id = id;
                _clip = clip;
                _volume = volume;
                _loop = loop;
            }

            public MusicId Id => _id;
            public AudioClip Clip => _clip;
            public float Volume => _volume;
            public bool Loop => _loop;
        }

        [SerializeField] private List<SoundEntry> _sounds = new List<SoundEntry>();
        [SerializeField] private List<MusicEntry> _music = new List<MusicEntry>();

        // 배경음악이 바뀔 때 이전 곡이 줄고 새 곡이 커지는 시간.
        [SerializeField] private float _musicFadeSeconds = 0.8f;

        public float MusicFadeSeconds => _musicFadeSeconds;

        public SoundEntry FindSound(SoundId id)
        {
            foreach (var entry in _sounds)
            {
                if (entry.Id == id)
                {
                    return entry;
                }
            }

            return null;
        }

        public MusicEntry FindMusic(MusicId id)
        {
            foreach (var entry in _music)
            {
                if (entry.Id == id)
                {
                    return entry;
                }
            }

            return null;
        }

        // 에디터 도구가 파일 이름을 보고 목록을 채울 때 쓴다.
        public void SetEntries(List<SoundEntry> sounds, List<MusicEntry> music)
        {
            _sounds = sounds;
            _music = music;
        }
    }
}
