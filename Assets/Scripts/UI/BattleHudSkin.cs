using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 씬에 놓인 HUD(패널, HP 막대)에 RuneUI 그림을 입힌다. 배치와 글자는 그대로 두고 배경 그림만 바꾼다.
    // 글자 겹은 특정 순간의 글자가 그림으로 굳어 있어서 쓰지 않는다.
    [Serializable]
    public class BattleHudSkin
    {
        [SerializeField] private string _playerPath = "컴포넌트/HUD_플레이어/기본";
        [SerializeField] private string _enemyPath = "컴포넌트/HUD_상대/기본";
        [SerializeField] private string _panelLayer = "_hud_배경";
        [SerializeField] private string _barLayer = "hpbar_배경";
        [SerializeField] private string _fillLayer = "fill_배경";

        // 프로토타입 CSS의 box-shadow 5px 5px rgba(0,0,0,.3)와 HP 막대 테두리 3px(1440 기준)을 무대 배율로 늘려 쓴다.
        [SerializeField] private float _shadowCss = 5f;
        [SerializeField] private Color _shadowColor = new Color(0f, 0f, 0f, 0.3f);
        [SerializeField] private float _barBorderCss = 3f;

        public void Apply(RectTransform hud, RectTransform bar, bool isPlayer)
        {
            string path = isPlayer ? _playerPath : _enemyPath;
            SkinPanel(hud, path);
            SkinBar(bar, path);
        }

        private void SkinPanel(RectTransform hud, string path)
        {
            var image = hud.GetComponent<Image>();
            var sprite = RuneUiKit.LoadBoxSprite(path, _panelLayer);
            if (image == null || sprite == null)
            {
                return;
            }

            SetSliced(image, sprite);

            // 피격 반응이 이 Image의 색을 깜빡이므로 그림자는 같은 Image에 붙여 함께 움직이게 한다.
            var shadow = hud.gameObject.AddComponent<Shadow>();
            float distance = _shadowCss * RuneUiKit.Scale;
            shadow.effectDistance = new Vector2(distance, -distance);
            shadow.effectColor = _shadowColor;
        }

        // HpBarView는 Fill의 앵커 끝을 줄여 길이를 바꾼다. 칸 무늬가 찌그러지지 않도록 무늬는 막대 전체 폭으로 두고 Fill이 잘라 보이게 한다.
        private void SkinBar(RectTransform bar, string path)
        {
            var image = bar.GetComponent<Image>();
            var barSprite = RuneUiKit.LoadBoxSprite(path, _barLayer);
            var fillSprite = RuneUiKit.LoadBoxSprite(path, _fillLayer);
            var fill = bar.Find("Fill") as RectTransform;
            if (image == null || barSprite == null || fillSprite == null || fill == null)
            {
                return;
            }

            SetSliced(image, barSprite);

            float inset = _barBorderCss * RuneUiKit.Scale;
            fill.offsetMin = new Vector2(inset, inset);
            fill.offsetMax = new Vector2(-inset, -inset);
            var fillImage = fill.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.color = Color.clear;
            }

            fill.gameObject.AddComponent<RectMask2D>();
            var go = new GameObject("Segments", typeof(RectTransform));
            go.layer = fill.gameObject.layer;
            go.transform.SetParent(fill, false);
            var segments = (RectTransform)go.transform;
            segments.anchorMin = new Vector2(0f, 0f);
            segments.anchorMax = new Vector2(0f, 1f);
            segments.pivot = new Vector2(0f, 0.5f);
            segments.anchoredPosition = Vector2.zero;
            segments.sizeDelta = new Vector2(bar.rect.width - inset * 2f, 0f);
            var segmentImage = go.AddComponent<Image>();
            segmentImage.sprite = fillSprite;
            segmentImage.raycastTarget = false;
        }

        private static void SetSliced(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
        }
    }
}
