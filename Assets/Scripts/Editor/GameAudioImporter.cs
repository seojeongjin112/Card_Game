using UnityEditor;
using UnityEngine;

namespace Poker_Card.EditorTools
{
    // Assets/Audio 아래 소리 파일을 들여올 때 설정을 맞춘다.
    // 배경음악(BGM)은 길어서 통째로 메모리에 올리지 않고 스트리밍하며 압축한다.
    // 효과음(SFX)은 짧고 자주 겹쳐 나므로 미리 풀어 두어 재생 지연이 없게 한다.
    public class GameAudioImporter : AssetPostprocessor
    {
        private const string MusicRoot = "Assets/Audio/BGM/";
        private const string SfxRoot = "Assets/Audio/SFX/";
        private const float MusicQuality = 0.6f;

        private void OnPreprocessAudio()
        {
            bool music = assetPath.StartsWith(MusicRoot);
            bool sfx = assetPath.StartsWith(SfxRoot);
            if (!music && !sfx)
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            if (music)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = MusicQuality;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                importer.loadInBackground = false;
            }

            settings.preloadAudioData = sfx;
            importer.defaultSampleSettings = settings;
        }
    }
}
