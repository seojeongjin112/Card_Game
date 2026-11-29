using System;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // "정말 ~할까요?"를 묻는 작은 창(프로토타입 confirmModal). 취소·확인 두 버튼이 있고,
    // 창 밖을 누르거나 Esc를 누르면 취소로 본다. 열 때마다 새로 만들고 닫으면 지운다.
    public class UiConfirmWindow : MonoBehaviour
    {
        private const string SkinPath = "컴포넌트/확인_창";
        private const string ButtonPath = "컴포넌트/설정_창";

        // 1440 기준 프로토타입 크기와 글자 크기.
        private const float WidthCss = 468f;
        private const float PaddingCss = 30f;
        private const float TitleFontCss = 24f;
        private const float BodyFontCss = 14f;
        private const float ButtonHeightCss = 47f;
        private const float ButtonFontCss = 17f;
        private const float ButtonPadCss = 20f;
        private const float GapCss = 10f;
        private const string CancelLabel = "취소";

        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color TextColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        private static readonly Color MutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);

        private Action _onOk;
        private Action _onCancel;

        public static UiConfirmWindow Show(RectTransform parent, Font font, string title, string message, string okLabel, bool danger, Action onOk)
        {
            return Show(parent, font, title, message, okLabel, danger, onOk, CancelLabel, null);
        }

        // 두 번째(회색) 버튼에도 할 일을 붙일 때 쓴다(예: 이어하기 / 새 게임). 창 밖·Esc는 여전히 아무것도 하지 않고 닫는다.
        public static UiConfirmWindow Show(RectTransform parent, Font font, string title, string message, string okLabel, bool danger, Action onOk,
            string cancelLabel, Action onCancel)
        {
            var go = new GameObject("ConfirmWindow", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var window = go.AddComponent<UiConfirmWindow>();
            window._onOk = onOk;
            window._onCancel = onCancel;
            window.Build(font, title, message, okLabel, cancelLabel, danger);
            GameAudio.Play(SoundId.UiOpen);
            return window;
        }

        private void Build(Font font, string title, string message, string okLabel, string cancelLabel, bool danger)
        {
            float s = RuneUiKit.Scale;
            var root = (RectTransform)transform;
            UiBuild.Stretch(root);
            var dim = gameObject.AddComponent<Image>();
            dim.color = DimColor;
            gameObject.AddComponent<Button>().onClick.AddListener(Close);

            float width = WidthCss * s;
            float pad = PaddingCss * s;
            var box = UiBuild.AddImage("Box", root, new Color(0.06f, 0.23f, 0.18f, 1f));
            SetSkin(box, RuneUiKit.LoadBoxSprite(SkinPath, "mbox_배경"));
            var boxRect = box.rectTransform;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0.5f);

            // 창 안을 눌러도 바깥(닫기) 판정으로 넘어가지 않게 상자가 클릭을 받아 삼킨다.
            box.raycastTarget = true;
            box.gameObject.AddComponent<UiClickRelay>();

            var titleText = AddText(boxRect, font, Mathf.RoundToInt(TitleFontCss * s), TextColor, FontStyle.Bold);
            titleText.text = title;
            var body = AddText(boxRect, font, Mathf.RoundToInt(BodyFontCss * s), MutedColor, FontStyle.Normal);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.text = message;

            float y = pad;
            float titleHeight = TitleFontCss * s * 1.45f;
            Place(titleText.rectTransform, pad, y, width - pad * 2f, titleHeight);
            y += titleHeight + GapCss * s;
            body.rectTransform.sizeDelta = new Vector2(width - pad * 2f, 0f);
            float bodyHeight = Mathf.Max(BodyFontCss * s * 1.6f, body.preferredHeight);
            Place(body.rectTransform, pad, y, width - pad * 2f, bodyHeight);
            y += bodyHeight + GapCss * 2f * s;

            float buttonHeight = ButtonHeightCss * s;
            var ok = AddButton(boxRect, font, okLabel, danger ? "006_3_cfOk_btn_배경" : null, danger, OnOk);
            var cancel = AddButton(boxRect, font, cancelLabel, "004_3_cfNo_btn_배경", false, OnCancel);
            float okWidth = ok.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            float cancelWidth = cancel.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            Place((RectTransform)ok.transform, width - pad - okWidth, y, okWidth, buttonHeight);
            Place((RectTransform)cancel.transform, width - pad - okWidth - GapCss * s - cancelWidth, y, cancelWidth, buttonHeight);
            y += buttonHeight + pad;
            boxRect.sizeDelta = new Vector2(width, y);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private void OnOk()
        {
            GameAudio.Play(SoundId.UiConfirm);
            var action = _onOk;
            Close();
            action?.Invoke();
        }

        private void OnCancel()
        {
            var action = _onCancel;
            Close();
            action?.Invoke();
        }

        private void Close()
        {
            Destroy(gameObject);
        }

        // 확인 버튼: 위험한 일(항복·초기화)은 빨강, 아니면 파랑. 취소는 회색.
        private Button AddButton(RectTransform parent, Font font, string label, string layer, bool danger, UnityEngine.Events.UnityAction onClick)
        {
            var image = UiBuild.AddButton("Button", parent, font, Color.white, label, Mathf.RoundToInt(ButtonFontCss * RuneUiKit.Scale), onClick);
            var sprite = layer != null
                ? RuneUiKit.LoadBoxSprite(SkinPath, layer)
                : RuneUiKit.LoadBoxSprite(ButtonPath, "055_3_stX_btn_배경");
            SetSkin(image, sprite);
            var button = image.GetComponent<Button>();
            UiBuild.SetButtonColors(button, Color.white);
            return button;
        }

        private static Text AddText(RectTransform parent, Font font, int size, Color color, FontStyle style)
        {
            var text = UiBuild.AddText("Text", parent, font, size, color, style, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            return text;
        }

        // 상자 왼쪽 위 기준으로 놓는다.
        private static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetSkin(Image image, Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
        }
    }
}
