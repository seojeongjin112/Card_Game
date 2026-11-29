using System;
using System.IO;
using UnityEngine;

namespace Poker_Card
{
    // 이어하기 저장본을 파일 하나로 쓰고 읽는다. 게임을 껐다 켜도 남도록 persistentDataPath에 둔다.
    public static class BattleSaveStore
    {
        private const string FileName = "battle_save.json";

        // 저장 형식이 바뀌면 올린다. 다른 판의 파일은 읽지 않고 없는 것으로 본다.
        public const int CurrentVersion = 1;

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave => TryLoad(out _);

        public static void Save(BattleSaveData data)
        {
            data.Version = CurrentVersion;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data));
            }
            catch (Exception e)
            {
                Debug.LogWarning("전투 저장에 실패했습니다: " + e.Message);
            }
        }

        public static bool TryLoad(out BattleSaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(FilePath))
                {
                    return false;
                }

                data = JsonUtility.FromJson<BattleSaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("전투 저장본을 읽지 못했습니다: " + e.Message);
                data = null;
            }

            return data != null && data.Version == CurrentVersion && data.Round > 0;
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("전투 저장본을 지우지 못했습니다: " + e.Message);
            }
        }
    }
}
