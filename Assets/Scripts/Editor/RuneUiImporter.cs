using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poker_Card.EditorTools
{
    // Assets/Resources/RuneUI 아래의 분해 UI 이미지를 들여올 때 설정을 맞춘다.
    // PNG는 1440x810 화면의 2배 해상도로 그려졌고 우리 무대는 1920x1080이므로, 2 × (1440/1920) = 1.5배 → Pixels Per Unit 150이면
    // 무대 좌표 한 칸과 PNG가 같은 크기가 된다. 9-slice 테두리는 같은 폴더의 layout.json(nineSlicePx2x)에서 읽는다.
    public class RuneUiImporter : AssetPostprocessor
    {
        private const string Root = "Assets/Resources/RuneUI/";
        private const float PixelsPerUnit = 150f;
        private const string RecolorFolder = "/AI난이도_카드/";
        private const string FullCardFolder = "/효과카드완성/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;

            // 완성된 카드 그림은 큰 원본(816x1104)을 작게 줄여 보여 주므로 밉맵으로 지글거림을 막고, 압축해서 메모리를 줄인다.
            if (assetPath.Contains(FullCardFolder))
            {
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }

            // AI 난이도 카드는 "보통" 주황색으로만 내보내져 있어, 쉬움·어려움 색으로 바꿔 칠하려면 화면이 픽셀을 읽어야 한다.
            importer.isReadable = assetPath.Contains(RecolorFolder);

            int border = ReadNineSlice(assetPath);
            if (border > 0)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteBorder = new Vector4(border, border, border, border);
                importer.SetTextureSettings(settings);
            }
        }

        // 같은 폴더의 layout.json에서 이 파일 이름의 nineSlicePx2x 값을 찾는다. 간단한 글자 검색으로 충분하다.
        private static int ReadNineSlice(string path)
        {
            string folder = Path.GetDirectoryName(path);
            string layout = Path.Combine(folder ?? string.Empty, "layout.json");
            if (!File.Exists(layout))
            {
                return 0;
            }

            string json = File.ReadAllText(layout);
            string key = "\"file\": \"" + Path.GetFileName(path) + "\"";
            int index = json.IndexOf(key, System.StringComparison.Ordinal);
            if (index < 0)
            {
                return 0;
            }

            int slice = json.IndexOf("\"nineSlicePx2x\":", index, System.StringComparison.Ordinal);
            int next = json.IndexOf("\"file\":", index + key.Length, System.StringComparison.Ordinal);
            if (slice < 0 || (next >= 0 && slice > next))
            {
                return 0;
            }

            int start = slice + "\"nineSlicePx2x\":".Length;
            int end = start;
            while (end < json.Length && (char.IsWhiteSpace(json[end]) || char.IsDigit(json[end]) || json[end] == '.'))
            {
                end++;
            }

            float.TryParse(json.Substring(start, end - start).Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value);
            return Mathf.RoundToInt(value);
        }
    }
}
