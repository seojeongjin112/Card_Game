using System;
using UnityEngine;

namespace Core
{
    // 효과음·배경음악 크기와 음소거를 기기에 저장한다. 바뀌면 Changed로 알려 오디오와 설정 창이 따라간다.
    public static class GameAudioSettings
    {
        private const string SfxKey = "audio_sfx";
        private const string MusicKey = "audio_music";
        private const string MuteKey = "audio_mute";

        // 프로토타입 기본값(AOPT): 효과음 0.8, 배경음악 0.55, 음소거 끔.
        private const float DefaultSfx = 0.8f;
        private const float DefaultMusic = 0.55f;

        private static bool _loaded;
        private static float _sfx;
        private static float _music;
        private static bool _muted;

        public static event Action Changed;

        public static float SfxVolume
        {
            get { Load(); return _sfx; }
            set { Load(); _sfx = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, _sfx); Notify(); }
        }

        public static float MusicVolume
        {
            get { Load(); return _music; }
            set { Load(); _music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, _music); Notify(); }
        }

        public static bool Muted
        {
            get { Load(); return _muted; }
            set { Load(); _muted = value; PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); Notify(); }
        }

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            _sfx = PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
            _music = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
            _muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        }

        private static void Notify()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
