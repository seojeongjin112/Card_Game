using System;
using System.Collections.Generic;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // 프로토타입 openReplace: 효과카드 칸이 가득 찼을 때 새 카드를 받으려면 기존 카드 1장을 버리게 하는 "카드 교체" 창.
    // 위에 FULL 안내, 가운데에 기존 장착 카드, 아래에 새 카드와 교체 미리보기(얻는 효과·잃는 효과), 맨 아래에 포기·확정 버튼.
    // 짐꾼처럼 칸을 늘려 주는 카드를 버리면 남은 카드가 넘치므로 그런 카드는 확정할 수 없다.
    // 수치는 프로토타입 1440 무대 px이고 무대 배율로 늘린다. 창 밖 클릭으로는 닫히지 않는다(프로토타입 lock).
    public class UiReplaceWindow : MonoBehaviour
    {
        private const string SkinPath = "컴포넌트/카드교체_창";

        private const float WidthCss = 928f;
        private const float PadCss = 32f;
        private const float HeaderHeightCss = 51f;
        private const float TitleGapCss = 16f;
        private const float TitleHeightCss = 32f;
        private const float CardsGapTopCss = 10f;
        private const float CardsRowCss = 191f;
        private const float CardHeightCss = 186f;
        private const float CardGapCss = 12f;
        private const float BottomGapCss = 18f;
        private const float BottomHeightCss = 210f;
        private const float NewCardWidthCss = 150f;
        private const float PreviewGapCss = 22f;
        private const float FooterGapCss = 20f;
        private const float ButtonHeightCss = 47f;
        private const float ButtonPadCss = 20f;
        private const float SelectedLiftCss = 6f;
        private const float SelectedTiltDeg = 3f;
        private const float HoverLiftCss = 6f;
        private const float RingCss = 4f;
        private const float DiscardSeconds = 0.38f;

        private static readonly Color BoxColor = new Color(0.059f, 0.231f, 0.184f, 1f);
        private static readonly Color PanelColor = new Color(0.043f, 0.165f, 0.133f, 1f);
        private static readonly Color RedColor = new Color(1f, 0.353f, 0.235f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.878f, 0.541f, 1f);
        private static readonly Color GrayColor = new Color(0.247f, 0.298f, 0.278f, 1f);
        private static readonly Color LineColor = new Color(0.118f, 0.353f, 0.278f, 1f);
        private static readonly Color TextColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        private static readonly Color MutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        private static readonly Color GainColor = new Color(0.059f, 0.302f, 0.208f, 1f);
        private static readonly Color GainBorder = new Color(0.184f, 0.639f, 0.42f, 1f);
        private static readonly Color LoseColor = new Color(0.302f, 0.114f, 0.078f, 1f);
        private static readonly Color WarnColor = new Color(1f, 0.604f, 0.518f, 1f);
        private static readonly string[] GradeLetters = { "C", "R", "E", "L" };

        private sealed class OldCard
        {
            public RectTransform Rect;
            public Outline Ring;
            public CanvasGroup Group;
            public bool Hovered;
        }

        private EffectSideContext _side;
        private EffectCardData _newCard;
        private Font _font;
        private Action<int> _onConfirm;
        private Action _onGiveUp;
        private readonly List<OldCard> _cards = new List<OldCard>();
        private int _selected = -1;
        private Text _chip;
        private Image _chipBack;
        private RectTransform _preview;
        private Button _confirm;
        private Button _giveUp;
        private float _discardClock = -1f;

        private static float S => RuneUiKit.Scale;

        public static UiReplaceWindow Show(RectTransform parent, Font font, EffectSideContext side, EffectCardData newCard,
            Action<int> onConfirm, Action onGiveUp)
        {
            var go = new GameObject("ReplaceWindow", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var window = go.AddComponent<UiReplaceWindow>();
            window._side = side;
            window._newCard = newCard;
            window._font = font;
            window._onConfirm = onConfirm;
            window._onGiveUp = onGiveUp;
            window.Build();
            GameAudio.Play(SoundId.UiOpen);
            return window;
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            UiBuild.Stretch(root);

            // 창 밖은 눌러도 닫히지 않게 투명한 막으로 클릭만 막는다.
            var block = gameObject.AddComponent<Image>();
            block.color = Color.clear;

            float width = WidthCss * S;
            float pad = PadCss * S;
            float inner = width - pad * 2f;
            var box = AddPanel("Box", root, BoxColor, "mbox_배경");
            var boxRect = box.rectTransform;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0.5f);

            float y = 28f * S;
            BuildHeader(boxRect, pad, y, inner);
            y += (HeaderHeightCss + TitleGapCss) * S;
            BuildTitleRow(boxRect, pad, y, inner);
            y += (TitleHeightCss + CardsGapTopCss) * S;
            BuildOldCards(boxRect, pad, y, inner);
            y += (CardsRowCss + BottomGapCss) * S;
            BuildNewCard(boxRect, pad, y);
            float previewLeft = pad + (NewCardWidthCss + PreviewGapCss) * S;
            _preview = AddPanel("Preview", boxRect, PanelColor, "rpPrev_rp-prev_배경").rectTransform;
            UiBuild.Place(_preview, previewLeft, y, width - pad - previewLeft, BottomHeightCss * S);
            y += (BottomHeightCss + FooterGapCss) * S;
            BuildFooter(boxRect, pad, y, inner);
            y += ButtonHeightCss * S + 28f * S;
            boxRect.sizeDelta = new Vector2(width, y);

            RefreshSelection();
        }

        private void BuildHeader(RectTransform box, float left, float top, float width)
        {
            var header = AddPanel("Header", box, PanelColor, "rp-h_배경");
            UiBuild.Place(header.rectTransform, left, top, width, HeaderHeightCss * S);
            var inventory = _side.Inventory;
            var tag = AddTag(header.rectTransform, "FULL " + inventory.Equipped.Count + "/" + inventory.SlotCount, "003_3_tagb_배경", 11f);
            UiBuild.Place(tag.rectTransform, 19f * S, 15.5f * S, tag.rectTransform.sizeDelta.x, 20f * S);
            var text = AddText(header.rectTransform, 15f, TextColor, FontStyle.Bold);
            text.text = "빈 슬롯이 없습니다. " + EffectCardFace.GetCodeText(_newCard) + " " + _newCard.DisplayName + "을(를) 받으려면 기존 카드 1장을 버리세요.";
            float textLeft = 19f * S + tag.rectTransform.sizeDelta.x + 14f * S;
            UiBuild.Place(text.rectTransform, textLeft, 0f, width - textLeft, HeaderHeightCss * S);
        }

        private void BuildTitleRow(RectTransform box, float left, float top, float width)
        {
            var title = AddText(box, 18f, TextColor, FontStyle.Bold);
            title.text = "기존 장착";
            UiBuild.Place(title.rectTransform, left, top, width * 0.5f, TitleHeightCss * S);

            _chipBack = AddTag(box, string.Empty, "rpChip_tagb_배경", 12f);
            _chip = _chipBack.GetComponentInChildren<Text>();
            _chipBack.rectTransform.anchorMin = _chipBack.rectTransform.anchorMax = new Vector2(0f, 1f);
            _chipBack.rectTransform.pivot = new Vector2(1f, 0.5f);
            _chipBack.rectTransform.anchoredPosition = new Vector2(left + width, -(top + TitleHeightCss * S * 0.5f));
        }

        // 장수가 많아도(짐꾼으로 최대 7장) 창 밖으로 넘치지 않게 칸을 나눠 놓는다.
        private void BuildOldCards(RectTransform box, float left, float top, float width)
        {
            var equipped = _side.Inventory.Equipped;
            int count = equipped.Count;
            float gap = CardGapCss * S;
            float cell = (width - gap * (count - 1)) / Mathf.Max(1, count);
            float height = CardHeightCss * S;
            float cardWidth = Mathf.Min(cell, height * EffectCardFace.ArtSize.x / EffectCardFace.ArtSize.y);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var holder = new GameObject("Old" + i, typeof(RectTransform));
                holder.layer = gameObject.layer;
                holder.transform.SetParent(box, false);
                var rect = (RectTransform)holder.transform;
                UiBuild.Place(rect, left + i * (cell + gap) + (cell - cardWidth) * 0.5f, top + (CardsRowCss - CardHeightCss) * S, cardWidth, height);
                var hit = holder.AddComponent<Image>();
                hit.color = Color.clear;
                var button = holder.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => Select(index));
                var hover = holder.AddComponent<UiHoverRelay>();

                var face = AddFace(rect, equipped[i], new Vector2(cardWidth, height));
                var ring = AddRing(face);
                var entry = new OldCard { Rect = face.transform as RectTransform, Ring = ring, Group = holder.AddComponent<CanvasGroup>() };
                hover.Changed += over => entry.Hovered = over;
                _cards.Add(entry);
            }
        }

        private void BuildNewCard(RectTransform box, float left, float top)
        {
            var size = new Vector2(NewCardWidthCss, BottomHeightCss) * S;
            var holder = new GameObject("NewCard", typeof(RectTransform));
            holder.layer = gameObject.layer;
            holder.transform.SetParent(box, false);
            var rect = (RectTransform)holder.transform;
            UiBuild.Place(rect, left, top, size.x, size.y);
            var face = AddFace(rect, _newCard, size);
            var ring = AddRing(face);
            if (ring != null)
            {
                ring.effectColor = GoldColor;
            }
        }

        private void BuildFooter(RectTransform box, float left, float top, float width)
        {
            var note = AddText(box, 13f, MutedColor, FontStyle.Normal);
            note.text = "교체 후 기존 카드의 쿨타임은 새 카드에 이어지지 않습니다";
            UiBuild.Place(note.rectTransform, left, top, width * 0.6f, ButtonHeightCss * S);

            _confirm = AddButton(box, "교체 확정", "rpOk_btn_배경", RedColor, OnConfirm);
            _giveUp = AddButton(box, "새 카드 포기", "rpNo_btn_배경", GrayColor, OnGiveUp);
            float okWidth = _confirm.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * S;
            float noWidth = _giveUp.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * S;
            float height = ButtonHeightCss * S;
            UiBuild.Place((RectTransform)_confirm.transform, left + width - okWidth, top, okWidth, height);
            UiBuild.Place((RectTransform)_giveUp.transform, left + width - okWidth - 10f * S - noWidth, top, noWidth, height);
        }

        private void Select(int index)
        {
            if (_discardClock >= 0f)
            {
                return;
            }

            GameAudio.Play(SoundId.CardSelect);
            _selected = index;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            var inventory = _side.Inventory;
            bool picked = _selected >= 0;
            bool allowed = picked && inventory.CanReplace(_selected, _newCard);
            var old = picked ? inventory.Equipped[_selected] : null;

            _chip.text = !picked ? "버릴 카드를 선택하세요"
                : allowed ? EffectCardFace.GetCodeText(old) + " " + old.DisplayName + " 버리기"
                : old.DisplayName + "은(는) 버릴 수 없습니다";
            _chipBack.rectTransform.sizeDelta = new Vector2(_chip.preferredWidth + 20f * S, 23f * S);
            _confirm.interactable = allowed;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].Ring != null)
                {
                    _cards[i].Ring.effectColor = i == _selected ? RedColor : Color.clear;
                }
            }

            BuildPreview(old, allowed);
        }

        // 미리보기 판을 매번 새로 채운다. 버릴 카드를 고르기 전에는 안내 문구만 보인다.
        private void BuildPreview(EffectCardData old, bool allowed)
        {
            for (int i = _preview.childCount - 1; i >= 0; i--)
            {
                Destroy(_preview.GetChild(i).gameObject);
            }

            float pad = 18f * S;
            float width = _preview.rect.width > 0f ? _preview.rect.width : _preview.sizeDelta.x;
            float inner = width - pad * 2f;
            var title = AddText(_preview, 17f, TextColor, FontStyle.Bold);
            UiBuild.Place(title.rectTransform, pad, 16f * S, inner, 24f * S);
            if (old == null)
            {
                title.text = "교체 미리보기";
                var hint = AddText(_preview, 13f, MutedColor, FontStyle.Normal);
                hint.text = "버릴 카드를 고르면 얻는 효과와 잃는 효과를 비교해 보여줍니다.";
                hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiBuild.Place(hint.rectTransform, pad, 50f * S, inner, 40f * S);
                return;
            }

            title.text = "교체 미리보기 · " + EffectCardFace.GetCodeText(old) + " → " + EffectCardFace.GetCodeText(_newCard);
            var inventory = _side.Inventory;
            var after = inventory.Preview(_newCard, _selected);
            var row = AddText(_preview, 13f, MutedColor, FontStyle.Normal);
            row.text = "장착   <b><color=#f4f1e8>" + inventory.Equipped.Count + "/" + inventory.SlotCount + " → " + after.Count + "/" + after.SlotCount + "</color></b>";
            row.supportRichText = true;
            UiBuild.Place(row.rectTransform, pad, 48f * S, inner, 22f * S);

            int cooldown = _side.Tracker.GetCooldown(old);
            float half = (inner - 10f * S) * 0.5f;
            AddCompare(pad, 80f * S, half, "얻는 효과", _newCard.DisplayName, _newCard.Description, GainColor, "gain_배경");
            AddCompare(pad + half + 10f * S, 80f * S, half, "잃는 효과", old.DisplayName,
                old.Description + (cooldown > 0 ? " (쿨타임 " + cooldown + "턴 남음)" : string.Empty), LoseColor, "lose_배경");

            if (!allowed)
            {
                var warn = AddText(_preview, 13f, WarnColor, FontStyle.Bold);
                warn.text = "⚠ " + old.DisplayName + "을(를) 버리면 장착 칸이 " + after.SlotCount + "칸으로 줄어 카드 " + after.Count + "장을 둘 수 없습니다. 다른 카드를 고르세요.";
                warn.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiBuild.Place(warn.rectTransform, pad, 170f * S, inner, 34f * S);
            }
        }

        private void AddCompare(float left, float top, float width, string label, string name, string description, Color color, string layer)
        {
            var panel = AddPanel(label, _preview, color, layer);
            UiBuild.Place(panel.rectTransform, left, top, width, 81f * S);
            var small = AddText(panel.rectTransform, 11f, label == "얻는 효과" ? GainBorder : RedColor, FontStyle.Bold);
            small.text = label;
            UiBuild.Place(small.rectTransform, 12f * S, 8f * S, width - 24f * S, 16f * S);
            var title = AddText(panel.rectTransform, 15f, TextColor, FontStyle.Bold);
            title.text = name;
            UiBuild.Place(title.rectTransform, 12f * S, 24f * S, width - 24f * S, 22f * S);
            var body = AddText(panel.rectTransform, 12f, TextColor, FontStyle.Normal);
            body.text = description;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.alignment = TextAnchor.UpperLeft;
            UiBuild.Place(body.rectTransform, 12f * S, 47f * S, width - 24f * S, 30f * S);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool selected = i == _selected;
                float lift = selected || card.Hovered ? (selected ? SelectedLiftCss : HoverLiftCss) * S : 0f;
                card.Rect.anchoredPosition = Vector2.Lerp(card.Rect.anchoredPosition, new Vector2(0f, lift), 1f - Mathf.Exp(-20f * dt));
                card.Rect.localRotation = Quaternion.Euler(0f, 0f, selected ? SelectedTiltDeg : 0f);
            }

            if (_discardClock >= 0f)
            {
                // 프로토타입 discard: 버린 카드가 아래로 떨어지며 사라진 뒤 창이 닫힌다.
                _discardClock += dt;
                float k = Mathf.Clamp01(_discardClock / DiscardSeconds);
                var card = _cards[_selected];
                card.Group.alpha = 1f - k;
                card.Rect.anchoredPosition = new Vector2(0f, -k * 60f * S);
                if (k >= 1f)
                {
                    var action = _onConfirm;
                    int index = _selected;
                    Destroy(gameObject);
                    action?.Invoke(index);
                }

                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnGiveUp();
            }
        }

        private void OnConfirm()
        {
            if (_selected < 0 || _discardClock >= 0f || !_side.Inventory.CanReplace(_selected, _newCard))
            {
                return;
            }

            GameAudio.Play(SoundId.UiConfirm);
            _confirm.interactable = false;
            _giveUp.interactable = false;
            _discardClock = 0f;
        }

        private void OnGiveUp()
        {
            if (_discardClock >= 0f)
            {
                return;
            }

            var action = _onGiveUp;
            Destroy(gameObject);
            action?.Invoke();
        }

        // ---------- 만들기 도우미 ----------

        private EffectCardFace AddFace(RectTransform parent, EffectCardData card, Vector2 size)
        {
            var face = EffectCardFace.Create(parent, _font, EffectCardFace.ArtSize);
            var rect = (RectTransform)face.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            float fit = Mathf.Min(size.x / EffectCardFace.ArtSize.x, size.y / EffectCardFace.ArtSize.y);
            rect.localScale = new Vector3(fit, fit, 1f);
            face.Show(card, "액티브", "패시브", null, EffectCardFace.GetGradeColor(card.Grade), GradeLetters[(int)card.Grade]);
            return face;
        }

        // 고른 카드의 빨강 테두리(outline 4px)를 카드 바탕 겹에 단다.
        private static Outline AddRing(EffectCardFace face)
        {
            var frame = face.FrameGraphic;
            if (frame == null)
            {
                return null;
            }

            var ring = frame.gameObject.AddComponent<Outline>();
            float k = RingCss * S / Mathf.Max(0.0001f, frame.transform.lossyScale.x / face.transform.parent.lossyScale.x);
            ring.effectDistance = new Vector2(k, k);
            ring.effectColor = Color.clear;
            return ring;
        }

        private Image AddPanel(string name, RectTransform parent, Color color, string layer)
        {
            var image = UiBuild.AddImage(name, parent, color);
            image.raycastTarget = name == "Box";
            SetSkin(image, RuneUiKit.LoadBoxSprite(SkinPath, layer));
            return image;
        }

        private Image AddTag(RectTransform parent, string label, string layer, float fontCss)
        {
            var image = UiBuild.AddImage("Tag", parent, GrayColor);
            image.raycastTarget = false;
            SetSkin(image, RuneUiKit.LoadBoxSprite(SkinPath, layer));
            var text = AddText(image.rectTransform, fontCss, Color.white, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = label;
            UiBuild.Stretch(text.rectTransform);
            image.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 20f * S, 20f * S);
            return image;
        }

        private Button AddButton(RectTransform parent, string label, string layer, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var image = UiBuild.AddButton(label, parent, _font, color, label, Mathf.RoundToInt(17f * S), onClick);
            var button = image.GetComponent<Button>();
            if (SetSkin(image, RuneUiKit.LoadBoxSprite(SkinPath, layer)))
            {
                UiBuild.SetButtonColors(button, Color.white);
            }

            return button;
        }

        private Text AddText(RectTransform parent, float sizeCss, Color color, FontStyle style)
        {
            var text = UiBuild.AddText("Text", parent, _font, Mathf.RoundToInt(sizeCss * S), color, style, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            return text;
        }

        private static bool SetSkin(Image image, Sprite sprite)
        {
            if (sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            return true;
        }
    }
}
