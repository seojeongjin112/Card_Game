using System;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // 프로토타입 cardDetail: 효과카드를 누르면 뜨는 "카드 상세" 창. 카드 그림·등급/종류 태그·설명·규칙 안내를 보여 주고,
    // 내 액티브는 아래 줄에 쿨타임 상태와 사용 버튼이 붙는다. 상대 카드는 정보만 보여 준다.
    // 창 밖을 누르거나 Esc·× 를 누르면 닫힌다. 열 때마다 새로 만들고 닫으면 지운다.
    public class UiCardDetailWindow : MonoBehaviour
    {
        private const string SkinPath = "컴포넌트/확인_창";

        // 1440 기준 프로토타입 크기(.cdet: 640 폭, 위아래 24 · 좌우 28 여백, 카드 150x200, 22px 간격).
        private const float WidthCss = 640f;
        private const float PadYCss = 24f;
        private const float PadXCss = 28f;
        private const float TitleFontCss = 22f;
        private const float TitleGapCss = 12f;
        private const float CardWidthCss = 150f;
        private const float CardHeightCss = 200f;
        private const float ColumnGapCss = 22f;
        private const float TagFontCss = 12f;
        private const float TagPadXCss = 10f;
        private const float TagPadYCss = 3f;
        private const float DescFontCss = 17f;
        private const float DescTopCss = 12f;
        private const float NoteFontCss = 13f;
        private const float NoteGapCss = 8f;
        private const float StatusTopCss = 18f;
        private const float StatusPadCss = 14f;
        private const float StatusFontCss = 15f;
        private const float ButtonHeightCss = 47f;
        private const float ButtonFontCss = 17f;
        private const float ButtonPadCss = 20f;
        private const float CloseSizeCss = 36f;

        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color BoxColor = new Color(0.059f, 0.231f, 0.184f, 1f);
        private static readonly Color TextColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        private static readonly Color MutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        private static readonly Color TagColor = new Color(0.247f, 0.298f, 0.278f, 1f);
        private static readonly Color LineColor = new Color(0.118f, 0.353f, 0.278f, 1f);
        private static readonly string[] GradeNames = { "Common", "Rare", "Epic", "Legend" };
        private static readonly string[] GradeLetters = { "C", "R", "E", "L" };

        // 내 액티브의 지금 상태. 사용 버튼과 아래 줄 문구가 이것으로 정해진다.
        public enum UseState
        {
            None,
            Ready,
            Cooling,
            UsedNow,
            Idle
        }

        private Action _onUse;

        public static UiCardDetailWindow Show(RectTransform parent, Font font, EffectCardData card, UseState state, int cooldown, Action onUse)
        {
            var go = new GameObject("CardDetailWindow", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var window = go.AddComponent<UiCardDetailWindow>();
            window._onUse = onUse;
            window.Build(font, card, state, cooldown);
            GameAudio.Play(SoundId.UiOpen);
            return window;
        }

        private void Build(Font font, EffectCardData card, UseState state, int cooldown)
        {
            float s = RuneUiKit.Scale;
            var root = (RectTransform)transform;
            UiBuild.Stretch(root);
            var dim = gameObject.AddComponent<Image>();
            dim.color = DimColor;
            gameObject.AddComponent<Button>().onClick.AddListener(Close);

            float width = WidthCss * s;
            float padX = PadXCss * s;
            float padY = PadYCss * s;
            var box = UiBuild.AddImage("Box", root, BoxColor);
            SetSkin(box, RuneUiKit.LoadBoxSprite(SkinPath, "mbox_배경"));
            var boxRect = box.rectTransform;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0.5f);

            // 창 안을 눌러도 바깥(닫기) 판정으로 넘어가지 않게 상자가 클릭을 받아 삼킨다.
            box.raycastTarget = true;
            box.gameObject.AddComponent<UiClickRelay>();

            float y = padY;
            var title = AddText(boxRect, font, TitleFontCss, TextColor, FontStyle.Bold);
            title.text = "카드 상세 · " + card.DisplayName;
            float titleHeight = TitleFontCss * s * 1.45f;
            UiBuild.Place(title.rectTransform, padX, y, width - padX * 2f - CloseSizeCss * s, titleHeight);
            AddCloseButton(boxRect, font, width, padY);
            y += titleHeight + TitleGapCss * s;

            // 왼쪽 카드 그림. 하단 문구는 카드 데이터(쿨타임·상시)를 그대로 쓴다.
            var cardSize = new Vector2(CardWidthCss, CardHeightCss) * s;
            var holder = new GameObject("Card", typeof(RectTransform));
            holder.layer = gameObject.layer;
            holder.transform.SetParent(boxRect, false);
            var holderRect = (RectTransform)holder.transform;
            UiBuild.Place(holderRect, padX, y, cardSize.x, cardSize.y);
            var face = EffectCardFace.Create(holderRect, font, EffectCardFace.ArtSize);
            var faceRect = (RectTransform)face.transform;
            faceRect.anchorMin = faceRect.anchorMax = faceRect.pivot = new Vector2(0.5f, 0.5f);
            faceRect.anchoredPosition = Vector2.zero;
            float fit = Mathf.Min(cardSize.x / EffectCardFace.ArtSize.x, cardSize.y / EffectCardFace.ArtSize.y);
            faceRect.localScale = new Vector3(fit, fit, 1f);
            face.Show(card, "액티브", "패시브", null, EffectCardFace.GetGradeColor(card.Grade), GradeLetters[(int)card.Grade]);

            float columnLeft = padX + cardSize.x + ColumnGapCss * s;
            float columnWidth = width - padX - columnLeft;
            float columnBottom = BuildInfo(boxRect, font, card, columnLeft, y, columnWidth);
            y = Mathf.Max(y + cardSize.y, columnBottom);

            if (card.IsActive && state != UseState.None)
            {
                y = BuildStatus(boxRect, font, card, state, cooldown, y, width);
            }

            boxRect.sizeDelta = new Vector2(width, y + padY);
        }

        // 오른쪽 열: 등급·종류·분류 태그, 굵은 설명, 규칙 안내. 열의 아래 끝을 돌려준다.
        private float BuildInfo(RectTransform box, Font font, EffectCardData card, float left, float top, float width)
        {
            float s = RuneUiKit.Scale;
            var tag = UiBuild.AddImage("Tag", box, TagColor);
            tag.raycastTarget = false;
            var tagText = AddText((RectTransform)tag.transform, font, TagFontCss, Color.white, FontStyle.Bold);
            tagText.alignment = TextAnchor.MiddleCenter;
            tagText.text = GradeNames[(int)card.Grade] + " · " + (card.IsActive ? "액티브" : "패시브") + " · "
                + EffectCardFace.GetCategoryLabel(card.Category);
            float tagHeight = (TagFontCss * 1.4f + TagPadYCss * 2f) * s;
            float tagWidth = tagText.preferredWidth + TagPadXCss * 2f * s;
            UiBuild.Place(tag.rectTransform, left, top, tagWidth, tagHeight);
            UiBuild.Stretch(tagText.rectTransform);

            float y = top + tagHeight + DescTopCss * s;
            var desc = AddText(box, font, DescFontCss, TextColor, FontStyle.Bold);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.alignment = TextAnchor.UpperLeft;
            desc.text = card.Description;
            desc.rectTransform.sizeDelta = new Vector2(width, 0f);
            float descHeight = Mathf.Max(DescFontCss * s * 1.4f, desc.preferredHeight);
            UiBuild.Place(desc.rectTransform, left, y, width, descHeight);
            y += descHeight + NoteGapCss * s;

            var note = AddText(box, font, NoteFontCss, MutedColor, FontStyle.Normal);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            note.alignment = TextAnchor.UpperLeft;
            note.lineSpacing = 1.15f;
            note.text = card.IsActive
                ? "수동 발동 · 패 제출 전 사용\n기본 쿨타임 " + card.Cooldown + "턴 · 사용하면 상대에게 공개\n사용 후 취소·재사용 불가"
                : "패시브 · 매 턴 자동 적용 · 상대에게 공개";
            note.rectTransform.sizeDelta = new Vector2(width, 0f);
            float noteHeight = note.preferredHeight;
            UiBuild.Place(note.rectTransform, left, y, width, noteHeight);
            return y + noteHeight;
        }

        // 아래 줄(.cd-s): 점선 위에 왼쪽은 상태, 오른쪽은 사용 버튼. 줄의 아래 끝을 돌려준다.
        private float BuildStatus(RectTransform box, Font font, EffectCardData card, UseState state, int cooldown, float top, float width)
        {
            float s = RuneUiKit.Scale;
            float padX = PadXCss * s;
            float y = top + StatusTopCss * s;
            var line = UiBuild.AddImage("Line", box, LineColor);
            line.raycastTarget = false;
            UiBuild.Place(line.rectTransform, padX, y, width - padX * 2f, 2f * s);
            y += StatusPadCss * s;

            bool can = state == UseState.Ready;
            string head = state == UseState.Cooling ? "쿨다운 · " + cooldown + "턴 남음"
                : state == UseState.UsedNow ? "이번 턴 사용함" : "준비 완료";
            string sub = state == UseState.Ready ? "지금 사용할 수 있습니다"
                : state == UseState.Cooling ? "다음 턴 시작 시 " + cooldown + " → " + (cooldown - 1)
                : state == UseState.UsedNow ? string.Empty : "전투 패 구성 / 쇼다운 준비 단계에서 사용 가능";
            string label = can ? card.DisplayName + " 사용" : state == UseState.Cooling ? "쿨다운 " + cooldown + " · 잠금" : "지금은 사용 불가";

            float buttonHeight = ButtonHeightCss * s;
            var headText = AddText(box, font, StatusFontCss, TextColor, FontStyle.Bold);
            headText.text = head;
            var subText = AddText(box, font, NoteFontCss, MutedColor, FontStyle.Normal);
            subText.text = sub;
            float half = buttonHeight * 0.5f;
            UiBuild.Place(headText.rectTransform, padX, y, width * 0.5f, half);
            UiBuild.Place(subText.rectTransform, padX, y + half, width * 0.5f, half);

            var image = UiBuild.AddButton("Use", box, font, Color.white, label, Mathf.RoundToInt(ButtonFontCss * s), OnUse);
            SetSkin(image, RuneUiKit.LoadBoxSprite(SkinPath, can ? "006_3_cfOk_btn_배경" : "004_3_cfNo_btn_배경"));
            var button = image.GetComponent<Button>();
            UiBuild.SetButtonColors(button, Color.white);
            button.interactable = can;
            float buttonWidth = image.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            UiBuild.Place(image.rectTransform, width - padX - buttonWidth, y, buttonWidth, buttonHeight);
            return y + buttonHeight;
        }

        private void AddCloseButton(RectTransform box, Font font, float width, float top)
        {
            float s = RuneUiKit.Scale;
            var image = UiBuild.AddButton("Close", box, font, Color.clear, "×", Mathf.RoundToInt(TitleFontCss * 1.3f * s), Close);
            image.GetComponentInChildren<Text>().color = TextColor;
            float size = CloseSizeCss * s;
            UiBuild.Place(image.rectTransform, width - PadXCss * s - size * 0.75f, top - size * 0.2f, size, size);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private void OnUse()
        {
            var action = _onUse;
            Close();
            action?.Invoke();
        }

        private void Close()
        {
            Destroy(gameObject);
        }

        private static Text AddText(RectTransform parent, Font font, float sizeCss, Color color, FontStyle style)
        {
            var text = UiBuild.AddText("Text", parent, font, Mathf.RoundToInt(sizeCss * RuneUiKit.Scale), color, style, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            return text;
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
