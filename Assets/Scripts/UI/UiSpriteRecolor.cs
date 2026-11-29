using System.Collections.Generic;
using UnityEngine;

namespace Poker_Card
{
    // 한 가지 색으로만 내보낸 에셋(예: AI 난이도 카드의 주황)을 다른 색으로 바꿔 칠한다.
    // 회색·흰색·검은색 성분은 그대로 두고, 원래 색 쪽으로 기운 만큼만 새 색 쪽으로 옮겨서 테두리·그림자·반투명 경계가 자연스럽게 따라간다.
    // 원본 텍스처가 읽기 가능해야 하며(RuneUiImporter가 해당 폴더만 켠다), 아니면 원본을 그대로 돌려준다.
    public static class UiSpriteRecolor
    {
        // 원래 색보다 더 진하게 칠해진 픽셀이 지나치게 밀리지 않도록 옮기는 비율에 상한을 둔다.
        private const float MaxShift = 1.2f;

        private static readonly Dictionary<(Sprite, Color32), Sprite> Cache = new Dictionary<(Sprite, Color32), Sprite>();

        public static Sprite Recolor(Sprite source, Color from, Color to)
        {
            if (source == null || from == to || !source.texture.isReadable)
            {
                return source;
            }

            var key = (source, (Color32)to);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var texture = source.texture;
            var pixels = texture.GetPixels32();
            Vector3 fromChroma = Chroma(from.r, from.g, from.b);
            float fromLength = Vector3.Dot(fromChroma, fromChroma);
            var shift = new Vector3(to.r - from.r, to.g - from.g, to.b - from.b);
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0)
                {
                    continue;
                }

                float r = p.r / 255f;
                float g = p.g / 255f;
                float b = p.b / 255f;
                float k = Mathf.Clamp(Vector3.Dot(Chroma(r, g, b), fromChroma) / fromLength, 0f, MaxShift);
                pixels[i] = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(r + shift.x * k) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(g + shift.y * k) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(b + shift.z * k) * 255f),
                    p.a);
            }

            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, false)
            {
                filterMode = texture.filterMode,
                wrapMode = TextureWrapMode.Clamp,
                name = texture.name + "_recolor"
            };
            copy.SetPixels32(pixels);
            copy.Apply(false, true);

            var pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            var sprite = Sprite.Create(copy, source.rect, pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
            sprite.name = source.name + "_recolor";
            Cache[key] = sprite;
            return sprite;
        }

        // 회색 축에서 벗어난 성분. 회색·흰색·검은색은 0이 된다.
        private static Vector3 Chroma(float r, float g, float b)
        {
            float mean = (r + g + b) / 3f;
            return new Vector3(r - mean, g - mean, b - mean);
        }
    }
}
