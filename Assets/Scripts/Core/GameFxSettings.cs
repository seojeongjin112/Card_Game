using System;
using UnityEngine;

namespace Core
{
    public enum ShakeLevel
    {
        Off,
        Normal,
        Strong
    }

    // 화면 흔들림 세기와 섬광 줄이기를 기기에 저장한다. 멀미나 빛에 민감한 사람을 위한 설정이다.
    public static class GameFxSettings
    {
        private const string ShakeKey = "fx_shake";
        private const string FlashKey = "fx_flash_low";

        // 프로토타입 값: 끄기 0, 보통 1, 강하게 1.7배.
        private const float StrongShakeScale = 1.7f;

        private static bool _loaded;
        private static ShakeLevel _shake;
        private static bool _flashLow;

        public static event Action Changed;

        public static ShakeLevel Shake
        {
            get { Load(); return _shake; }
            set { Load(); _shake = value; PlayerPrefs.SetInt(ShakeKey, (int)value); Notify(); }
        }

        public static bool FlashLow
        {
            get { Load(); return _flashLow; }
            set { Load(); _flashLow = value; PlayerPrefs.SetInt(FlashKey, value ? 1 : 0); Notify(); }
        }

        public static float ShakeScale
        {
            get
            {
                switch (Shake)
                {
                    case ShakeLevel.Off: return 0f;
                    case ShakeLevel.Strong: return StrongShakeScale;
                    default: return 1f;
                }
            }
        }

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            _shake = (ShakeLevel)PlayerPrefs.GetInt(ShakeKey, (int)ShakeLevel.Normal);
            _flashLow = PlayerPrefs.GetInt(FlashKey, 0) == 1;
        }

        private static void Notify()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
