using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 분해된 UI 에셋(Assets/Resources/RuneUI)을 layout.json대로 다시 쌓아 주는 도구.
    // 에셋은 1440x810 화면 기준 좌표라서, 1920x1080 무대에 맞게 4/3배로 늘려 놓는다.
    public static class RuneUiKit
    {
        public const float Scale = 1920f / 1440f;

        // 에셋·프로토타입 좌표의 기준 무대 크기(px).
        public static readonly Vector2 StageCss = new Vector2(1440f, 810f);
        private const string Root = "RuneUI/";

        // 글자 그림을 내보낼 때 글자 좌우에 붙은 여백(1440 기준 px). VT323 숫자 폭(0.4em)과 그림 폭의 차이의 절반이다.
        private const float GlyphPaddingCss = 6f;

        [Serializable]
        private sealed class LayoutData
        {
            public string component;
            public string state;
            public float pixelScale = 2f;
            public SizeData size;
            public LayerData[] layers;
        }

        [Serializable]
        private sealed class SizeData
        {
            public float w;
            public float h;
        }

        [Serializable]
        private sealed class RectData
        {
            public float x;
            public float y;
            public float w;
            public float h;
        }

        [Serializable]
        private sealed class ElementData
        {
            public string @class;
        }

        [Serializable]
        private sealed class LayerData
        {
            public int order;
            public string file;
            public string kind;
            public ElementData element;
            public string text;
            public RectData image;
            public RectData box;
            public float nineSlicePx2x;
        }

        [Serializable]
        private sealed class CharsetData
        {
            public GlyphData[] glyphs;
        }

        [Serializable]
        private sealed class GlyphData
        {
            public string @char;
            public string file;
            public float w;
            public float h;
        }

        // 한 겹. 원래 웹 요소의 클래스 이름과 글자를 함께 들고 있어서, 부르는 쪽이 "이 글자 겹을 숨기고 내 글자로 바꾸기" 같은 일을 할 수 있다.
        public sealed class Layer
        {
            public Image Image { get; internal set; }
            public string File { get; internal set; }
            public string Kind { get; internal set; }
            public string CssClass { get; internal set; }
            public string Text { get; internal set; }

            // 그림자를 뺀 실제 요소 영역(무대 좌표, 부품 왼쪽 위 기준, 아래로 +).
            public Rect Box { get; internal set; }

            public bool IsText => Kind == "text";
        }

        // 쌓아 올린 부품 하나. Root의 크기는 원래 부품 크기에 무대 배율을 곱한 값이다.
        public sealed class Part
        {
            public RectTransform Root { get; internal set; }
            public Vector2 Size { get; internal set; }
            public List<Layer> Layers { get; } = new List<Layer>();

            // 파일 이름이나 클래스 이름에 key가 들어간 첫 겹.
            public Layer Find(string key)
            {
                foreach (var layer in Layers)
                {
                    if (layer.File.Contains(key) || (layer.CssClass != null && layer.CssClass.Contains(key)))
                    {
                        return layer;
                    }
                }

                return null;
            }

            public List<Layer> FindAll(string key)
            {
                var result = new List<Layer>();
                foreach (var layer in Layers)
                {
                    if (layer.File.Contains(key) || (layer.CssClass != null && layer.CssClass.Contains(key)))
                    {
                        result.Add(layer);
                    }
                }

                return result;
            }
        }

        private static readonly Dictionary<string, LayoutData> LayoutCache = new Dictionary<string, LayoutData>();
        private static readonly Dictionary<string, CharsetData> CharsetCache = new Dictionary<string, CharsetData>();
        private static readonly Dictionary<string, Sprite> BoxSpriteCache = new Dictionary<string, Sprite>();

        public static bool Exists(string path)
        {
            return LoadLayout(path) != null;
        }

        // 겹 하나의 파일 이름과, 그림 영역·요소 영역(1440 기준 px, 왼쪽 위 기준). 그림 영역은 그림자·여백을 포함한다.
        public readonly struct LayerRects
        {
            public LayerRects(string file, Rect image, Rect box)
            {
                File = file;
                Image = image;
                Box = box;
            }

            public string File { get; }
            public Rect Image { get; }
            public Rect Box { get; }
        }

        // 파일 이름에 key가 들어간 겹들을 순서대로 돌려준다. 글자 한 자씩 나뉜 제목처럼 여러 겹을 따로 다룰 때 쓴다.
        public static List<LayerRects> GetLayerRects(string path, string fileContains)
        {
            var result = new List<LayerRects>();
            var layout = LoadLayout(path);
            if (layout == null)
            {
                return result;
            }

            var sorted = new List<LayerData>(layout.layers);
            sorted.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var data in sorted)
            {
                if (data.file.Contains(fileContains))
                {
                    result.Add(new LayerRects(data.file,
                        new Rect(data.image.x, data.image.y, data.image.w, data.image.h),
                        new Rect(data.box.x, data.box.y, data.box.w, data.box.h)));
                }
            }

            return result;
        }

        public static Sprite LoadLayerFile(string path, string file)
        {
            return LoadSprite(path, file);
        }

        public static bool HasCharset(string set)
        {
            return LoadCharset(set) != null;
        }

        // 세트 글자 그림의 원래 높이(여백 포함, 1440 기준 px). 우리 글자 크기에 맞춰 비율을 잡을 때 쓴다.
        public static float GetCharsetHeightCss(string set)
        {
            var charset = LoadCharset(set);
            return charset != null && charset.glyphs.Length > 0 ? charset.glyphs[0].h : 0f;
        }

        // path 예: "컴포넌트/HUD_플레이어/기본", "효과카드52/스페이드_Q_심판". 겹들은 파일 순서대로(아래에서 위로) 쌓인다.
        public static Part Build(string path, RectTransform parent)
        {
            var layout = LoadLayout(path);
            if (layout == null)
            {
                Debug.LogWarning("RuneUI 부품을 찾지 못했습니다: " + path);
                return null;
            }

            var go = new GameObject(layout.component + "_" + layout.state, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var root = (RectTransform)go.transform;
            var size = new Vector2(layout.size.w, layout.size.h) * Scale;
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.sizeDelta = size;

            var part = new Part { Root = root, Size = size };
            var sorted = new List<LayerData>(layout.layers);
            sorted.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var data in sorted)
            {
                var sprite = LoadSprite(path, data.file);
                var layerGo = new GameObject(System.IO.Path.GetFileNameWithoutExtension(data.file), typeof(RectTransform));
                layerGo.layer = root.gameObject.layer;
                layerGo.transform.SetParent(root, false);
                var rect = (RectTransform)layerGo.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(data.image.x, -data.image.y) * Scale;
                rect.sizeDelta = new Vector2(data.image.w, data.image.h) * Scale;

                var image = layerGo.AddComponent<Image>();
                image.sprite = sprite;
                image.raycastTarget = false;
                if (data.nineSlicePx2x > 0f && sprite != null && sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                }

                part.Layers.Add(new Layer
                {
                    Image = image,
                    File = data.file,
                    Kind = data.kind,
                    CssClass = data.element != null ? data.element.@class : null,
                    Text = data.text,
                    Box = new Rect(data.box.x * Scale, data.box.y * Scale, data.box.w * Scale, data.box.h * Scale)
                });
            }

            return part;
        }

        // 겹 하나의 그림만 따로 가져온다(버튼 상태별 배경처럼 Sprite Swap에 쓸 때).
        public static Sprite LoadLayerSprite(string path, string fileContains)
        {
            var layout = LoadLayout(path);
            if (layout == null)
            {
                return null;
            }

            foreach (var data in layout.layers)
            {
                if (data.file.Contains(fileContains))
                {
                    return LoadSprite(path, data.file);
                }
            }

            return null;
        }

        // 겹 그림에서 그림자·여백을 잘라 내고 요소 영역(box)만 남긴 스프라이트. 기존 UI의 Image에 배경만 입힐 때 쓴다.
        // 9-slice 테두리도 잘라 낸 만큼 줄여서, 어떤 크기의 Image에 넣어도 모서리가 그대로 유지된다.
        public static Sprite LoadBoxSprite(string path, string fileContains)
        {
            string key = path + "|" + fileContains;
            if (BoxSpriteCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            Sprite result = null;
            var layout = LoadLayout(path);
            var data = layout != null ? FindLayer(layout, fileContains) : null;
            var source = data != null ? LoadSprite(path, data.file) : null;
            if (source != null)
            {
                var texture = source.texture;
                float px = layout.pixelScale;
                float left = (data.box.x - data.image.x) * px;
                float top = (data.box.y - data.image.y) * px;
                float right = (data.image.x + data.image.w - data.box.x - data.box.w) * px;
                float bottom = texture.height - top - data.box.h * px;
                float width = Mathf.Min(data.box.w * px, texture.width - left);
                float height = Mathf.Min(data.box.h * px, texture.height - Mathf.Max(0f, bottom));
                var rect = new Rect(Mathf.Max(0f, left), Mathf.Max(0f, bottom), width, height);

                var border = Vector4.zero;
                if (data.nineSlicePx2x > 0f)
                {
                    float slice = data.nineSlicePx2x;
                    float maxX = rect.width * 0.5f;
                    float maxY = rect.height * 0.5f;
                    border = new Vector4(
                        Mathf.Clamp(slice - left, 0f, maxX),
                        Mathf.Clamp(slice - bottom, 0f, maxY),
                        Mathf.Clamp(slice - right, 0f, maxX),
                        Mathf.Clamp(slice - top, 0f, maxY));
                }

                result = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
                result.name = source.name + "_box";
            }

            BoxSpriteCache[key] = result;
            return result;
        }

        private static LayerData FindLayer(LayoutData layout, string fileContains)
        {
            foreach (var data in layout.layers)
            {
                if (data.file.Contains(fileContains))
                {
                    return data;
                }
            }

            return null;
        }

        // 숫자·문자세트로 글자 줄을 만든다. 오른쪽 끝(rightAlign)이나 왼쪽 끝 기준으로 붙이고, 만든 줄의 폭(여백 제외)을 돌려준다.
        // height가 0 이하이면 에셋 원래 크기(무대 배율)로 그린다. 세트에 없는 글자는 건너뛰고, 다시 쓸 때는 container 아래를 비운다.
        // 글자 그림마다 좌우 여백(GlyphPaddingCss)이 있어서 그 여백만큼 겹쳐 붙여야 원래 글자 간격이 된다.
        public static float SetDigits(RectTransform container, string set, string text, float height, bool rightAlign)
        {
            // Destroy는 프레임 끝에 지우므로, 같은 프레임에 새 글자와 겹쳐 보이지 않게 먼저 끈다.
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var old = container.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }

            var charset = LoadCharset(set);
            if (charset == null)
            {
                return 0f;
            }

            var glyphs = new List<GlyphData>();
            float total = 0f;
            foreach (char c in text)
            {
                var glyph = FindGlyph(charset, c);
                if (glyph == null)
                {
                    continue;
                }

                glyphs.Add(glyph);
                total += (glyph.w - GlyphPaddingCss * 2f) * GetGlyphRatio(glyph, height);
            }

            float x = rightAlign ? -total : 0f;
            foreach (var glyph in glyphs)
            {
                float ratio = GetGlyphRatio(glyph, height);
                float pad = GlyphPaddingCss * ratio;
                var go = new GameObject(glyph.@char, typeof(RectTransform));
                go.layer = container.gameObject.layer;
                go.transform.SetParent(container, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(rightAlign ? 1f : 0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(x - pad, 0f);
                rect.sizeDelta = new Vector2(glyph.w * ratio, glyph.h * ratio);
                var image = go.AddComponent<Image>();
                image.sprite = Resources.Load<Sprite>(Root + "숫자·문자세트/" + set + "/" + System.IO.Path.GetFileNameWithoutExtension(glyph.file));
                image.raycastTarget = false;
                x += glyph.w * ratio - pad * 2f;
            }

            return total;
        }

        private static float GetGlyphRatio(GlyphData glyph, float height)
        {
            return height > 0f ? height / glyph.h : Scale;
        }

        private static GlyphData FindGlyph(CharsetData charset, char c)
        {
            foreach (var glyph in charset.glyphs)
            {
                if (!string.IsNullOrEmpty(glyph.@char) && glyph.@char[0] == c)
                {
                    return glyph;
                }
            }

            return null;
        }

        private static LayoutData LoadLayout(string path)
        {
            if (LayoutCache.TryGetValue(path, out var cached))
            {
                return cached;
            }

            var asset = Resources.Load<TextAsset>(Root + path + "/layout");
            var layout = asset != null ? JsonUtility.FromJson<LayoutData>(asset.text) : null;
            LayoutCache[path] = layout;
            return layout;
        }

        private static CharsetData LoadCharset(string set)
        {
            if (CharsetCache.TryGetValue(set, out var cached))
            {
                return cached;
            }

            var asset = Resources.Load<TextAsset>(Root + "숫자·문자세트/" + set + "/charset");
            var charset = asset != null ? JsonUtility.FromJson<CharsetData>(asset.text) : null;
            CharsetCache[set] = charset;
            return charset;
        }

        private static Sprite LoadSprite(string path, string file)
        {
            return Resources.Load<Sprite>(Root + path + "/" + System.IO.Path.GetFileNameWithoutExtension(file));
        }
    }
}
