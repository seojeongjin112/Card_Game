using System;
using System.Collections.Generic;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Poker_Card
{
    // 설정 창(프로토타입 settingsModal 중 지금 있는 기능만): 효과음·배경음악 크기, 전체 음소거,
    // 화면 흔들림 세기, 섬광 줄이기, 덱 초기화. 값은 바로 저장되고 소리·연출에 즉시 반영된다.
    // 창 밖을 누르거나 Esc·닫기로 닫는다. 열 때마다 새로 만들고 닫으면 지운다.
    public class UiSettingsWindow : MonoBehaviour
    {
        private const string SkinPath = "컴포넌트/설정_창";

        // 1440 기준 프로토타입 배치 값.
        private const float WidthCss = 568f;
        private const float PaddingCss = 30f;
        private const float TitleFontCss = 22f;
        private const float LabelFontCss = 13f;
        private const float HintFontCss = 10.8f;
        private const float NumberFontCss = 22f;
        private const float SegHeightCss = 42.86f;
        private const float SegInsetCss = 3f;
        private const float RowGapCss = 12f;
        private const float LabelGapCss = 6f;
        private const float SliderLabelCss = 70f;
        private const float SliderLeftCss = 112f;
        private const float SliderHeightCss = 10f;
        private const float SliderRowCss = 28f;
        private const float NumberWidthCss = 40f;
        private const float HandleWidthCss = 14f;
        private const float HandleHeightCss = 22f;
        private const float ButtonHeightCss = 47f;
        private const float ButtonFontCss = 17f;
        private const float ButtonPadCss = 20f;

        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color TextColor = new Color(0.957f, 0.945f, 0.91f, 1f);
        private static readonly Color MutedColor = new Color(0.624f, 0.796f, 0.722f, 1f);
        private static readonly Color OnTextColor = new Color(0.059f, 0.231f, 0.184f, 1f);
        private static readonly Color FillColor = new Color(1f, 0.878f, 0.541f, 1f);
        private static readonly Color TrackColor = new Color(0.071f, 0.247f, 0.2f, 1f);

        private static UiSettingsWindow _open;

        private Font _font;
        private RectTransform _box;
        private float _width;
        private float _y;
        private Action _onDeckReset;

        // 전투 ☰ 메뉴로 열렸을 때만 쓴다. 아래 버튼 줄이 항복하기·로비로 나가기·계속하기로 바뀐다(프로토타입 battleMenu).
        private bool _battleMenu;
        private Action _onSurrender;
        private Action _onLeave;
        private bool _canSurrender;
        private readonly List<Action> _refreshers = new List<Action>();

        // 이미 열려 있으면 새로 만들지 않는다. onDeckReset은 덱을 기본으로 되돌린 뒤 화면을 다시 그리는 일을 맡긴다.
        public static void Open(RectTransform parent, Font font, Action onDeckReset)
        {
            var window = Create(parent, font);
            if (window == null)
            {
                return;
            }

            window._onDeckReset = onDeckReset;
            window.Build();
        }

        // 전투 중 ☰ 메뉴. 설정은 같고, 아래 버튼만 전투용이다. 끝난 전투에서는 항복 버튼이 꺼진다.
        public static void OpenBattleMenu(RectTransform parent, Font font, bool canSurrender, Action onSurrender, Action onLeave)
        {
            var window = Create(parent, font);
            if (window == null)
            {
                return;
            }

            window._battleMenu = true;
            window._canSurrender = canSurrender;
            window._onSurrender = onSurrender;
            window._onLeave = onLeave;
            window.Build();
        }

        private static UiSettingsWindow Create(RectTransform parent, Font font)
        {
            if (_open != null)
            {
                return null;
            }

            var go = new GameObject("SettingsWindow", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            _open = go.AddComponent<UiSettingsWindow>();
            _open._font = font;
            GameAudio.Play(SoundId.UiOpen);
            return _open;
        }

        private void OnEnable()
        {
            GameAudioSettings.Changed += Refresh;
            GameFxSettings.Changed += Refresh;
        }

        private void OnDisable()
        {
            GameAudioSettings.Changed -= Refresh;
            GameFxSettings.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            if (_open == this)
            {
                _open = null;
            }
        }

        private void Update()
        {
            // 확인 창이 위에 떠 있으면 Esc는 그 창이 먼저 받는다.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && transform.GetSiblingIndex() == transform.parent.childCount - 1)
            {
                Close();
            }
        }

        private void Build()
        {
            float s = RuneUiKit.Scale;
            var root = (RectTransform)transform;
            UiBuild.Stretch(root);
            gameObject.AddComponent<Image>().color = DimColor;
            gameObject.AddComponent<Button>().onClick.AddListener(Close);

            _width = WidthCss * s;
            float pad = PaddingCss * s;
            var box = UiBuild.AddImage("Box", root, new Color(0.06f, 0.23f, 0.18f, 1f));
            SetSkin(box, RuneUiKit.LoadBoxSprite(SkinPath, "mbox_배경"));
            box.gameObject.AddComponent<UiClickRelay>();
            _box = box.rectTransform;
            _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0.5f, 0.5f);

            _y = pad;
            var title = AddText(_box, Mathf.RoundToInt(TitleFontCss * s), TextColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.text = "설정";
            Place(title.rectTransform, pad, _y, _width - pad * 2f, TitleFontCss * s * 1.45f);
            _y += TitleFontCss * s * 1.45f + RowGapCss * s;

            AddLabel("사운드", null);
            AddSlider("효과음", () => GameAudioSettings.SfxVolume, v => GameAudioSettings.SfxVolume = v, true);
            AddSlider("배경음악", () => GameAudioSettings.MusicVolume, v => GameAudioSettings.MusicVolume = v, false);
            AddSegment(new[] { "소리 켜기", "전체 음소거" }, () => GameAudioSettings.Muted ? 1 : 0, i => GameAudioSettings.Muted = i == 1);

            AddLabel("화면 흔들림 · 타격감", "(멀미가 나면 줄이세요)");
            AddSegment(new[] { "끄기", "보통", "강하게" }, () => (int)GameFxSettings.Shake, i => GameFxSettings.Shake = (ShakeLevel)i);

            AddLabel("섬광 · 깜빡임", "(빛에 민감하다면 줄이세요)");
            AddSegment(new[] { "보통", "줄이기" }, () => GameFxSettings.FlashLow ? 1 : 0, i => GameFxSettings.FlashLow = i == 1);

            _y += RowGapCss * s;
            float buttonHeight = ButtonHeightCss * s;
            // 아래 버튼은 오른쪽 끝부터 왼쪽으로 놓는다. 맨 오른쪽 파란 버튼이 창을 닫는다.
            float right = _width - pad;
            if (_battleMenu)
            {
                right = PlaceFooter(AddButton("계속하기", "055_3_stX_btn_배경", Close), right, buttonHeight);
                right = PlaceFooter(AddButton("로비로 나가기", "051_3_stReset_btn_배경", Leave), right, buttonHeight);
                var surrender = AddButton("항복하기", "051_3_stReset_btn_배경", AskSurrender);
                surrender.interactable = _canSurrender;
                PlaceFooter(surrender, right, buttonHeight);
            }
            else
            {
                right = PlaceFooter(AddButton("닫기", "055_3_stX_btn_배경", Close), right, buttonHeight);

                // 덱 초기화는 화면을 다시 그릴 방법을 받은 곳(로비)에서만 보인다.
                if (_onDeckReset != null)
                {
                    PlaceFooter(AddButton("덱 초기화", "053_3_stDeck_btn_배경", AskDeckReset), right, buttonHeight);
                }
            }

            _y += buttonHeight + pad;
            _box.sizeDelta = new Vector2(_width, _y);
            Refresh();
        }

        private void AddLabel(string label, string hint)
        {
            float s = RuneUiKit.Scale;
            float pad = PaddingCss * s;
            float height = LabelFontCss * s * 1.5f;
            var text = AddText(_box, Mathf.RoundToInt(LabelFontCss * s), TextColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            text.text = label;
            Place(text.rectTransform, pad, _y, _width - pad * 2f, height);
            if (!string.IsNullOrEmpty(hint))
            {
                var small = AddText(_box, Mathf.RoundToInt(HintFontCss * s), MutedColor, FontStyle.Normal, TextAnchor.MiddleLeft);
                small.text = hint;
                Place(small.rectTransform, pad + text.preferredWidth + LabelGapCss * s, _y, _width, height);
            }

            _y += height + LabelGapCss * s;
        }

        // 효과음·배경음악 크기 막대. 효과음은 손을 뗄 때 들어 볼 수 있게 소리를 한 번 낸다.
        private void AddSlider(string label, Func<float> get, Action<float> set, bool previewSound)
        {
            float s = RuneUiKit.Scale;
            float pad = PaddingCss * s;
            float rowHeight = SliderRowCss * s;
            var name = AddText(_box, Mathf.RoundToInt(LabelFontCss * s), TextColor, FontStyle.Normal, TextAnchor.MiddleLeft);
            name.text = label;
            Place(name.rectTransform, pad, _y, SliderLabelCss * s, rowHeight);

            float trackWidth = _width - SliderLeftCss * s - pad - NumberWidthCss * s - LabelGapCss * s;
            var sliderGo = new GameObject("Slider", typeof(RectTransform));
            sliderGo.transform.SetParent(_box, false);
            var sliderRect = (RectTransform)sliderGo.transform;
            Place(sliderRect, SliderLeftCss * s, _y + (rowHeight - SliderHeightCss * s) * 0.5f, trackWidth, SliderHeightCss * s);

            // 에셋의 막대 그림(input_배경)에는 캡처 당시의 손잡이가 함께 찍혀 있어서 쓰지 않고, 같은 색 막대를 그린다.
            var track = UiBuild.AddImage("Track", sliderRect, TrackColor);
            UiBuild.Stretch(track.rectTransform);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderRect, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            UiBuild.Stretch(fillAreaRect);
            var fill = UiBuild.AddImage("Fill", fillAreaRect, FillColor);
            fill.raycastTarget = false;
            UiBuild.Stretch(fill.rectTransform);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderRect, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            UiBuild.Stretch(handleAreaRect);
            var handle = UiBuild.AddImage("Handle", handleAreaRect, Color.white);
            SetSkin(handle, RuneUiKit.LoadBoxSprite(SkinPath, "013_3_on_배경"));
            handle.rectTransform.sizeDelta = new Vector2(HandleWidthCss * s, HandleHeightCss * s);

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            var number = AddText(_box, Mathf.RoundToInt(NumberFontCss * s), TextColor, FontStyle.Bold, TextAnchor.MiddleRight);
            Place(number.rectTransform, _width - pad - NumberWidthCss * s, _y, NumberWidthCss * s, rowHeight);

            slider.onValueChanged.AddListener(v =>
            {
                set(v);
                number.text = Mathf.RoundToInt(v * 100f).ToString();
            });
            if (previewSound)
            {
                var trigger = sliderGo.AddComponent<EventTrigger>();
                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                entry.callback.AddListener(_ => GameAudio.Play(SoundId.UiCoin));
                trigger.triggers.Add(entry);
            }

            _refreshers.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                number.text = Mathf.RoundToInt(get() * 100f).ToString();
            });
            _y += rowHeight + LabelGapCss * s;
        }

        // 여러 칸 중 하나를 고르는 줄. 고른 칸만 흰 알약 바탕에 진한 글자로 보인다.
        private void AddSegment(string[] options, Func<int> get, Action<int> set)
        {
            float s = RuneUiKit.Scale;
            float pad = PaddingCss * s;
            float height = SegHeightCss * s;
            float inset = SegInsetCss * s;
            var back = UiBuild.AddImage("Segment", _box, new Color(0.04f, 0.16f, 0.13f, 1f));
            SetSkin(back, RuneUiKit.LoadBoxSprite(SkinPath, "005_2_seg_배경"));
            Place(back.rectTransform, pad, _y, _width - pad * 2f, height);

            var onSprite = RuneUiKit.LoadBoxSprite(SkinPath, "013_3_on_배경");
            float cellWidth = (_width - pad * 2f - inset * 2f) / options.Length;
            var cells = new Image[options.Length];
            var labels = new Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var cell = UiBuild.AddButton("Option", back.rectTransform, _font, Color.white, options[i],
                    Mathf.RoundToInt(LabelFontCss * s), () =>
                    {
                        set(index);
                        GameAudio.Play(SoundId.UiConfirm);
                    });
                UiBuild.SetButtonColors(cell.GetComponent<Button>(), Color.white);
                if (onSprite != null)
                {
                    cell.sprite = onSprite;
                    cell.type = onSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                }

                Place(cell.rectTransform, inset + cellWidth * i, inset, cellWidth, height - inset * 2f);
                cells[i] = cell;
                labels[i] = cell.GetComponentInChildren<Text>();
                labels[i].fontStyle = FontStyle.Bold;
            }

            _refreshers.Add(() =>
            {
                int selected = get();
                for (int i = 0; i < cells.Length; i++)
                {
                    bool on = i == selected;
                    cells[i].color = on ? Color.white : Color.clear;
                    labels[i].color = on ? OnTextColor : TextColor;
                }
            });
            _y += height + RowGapCss * s;
        }

        private Button AddButton(string label, string layer, UnityEngine.Events.UnityAction onClick)
        {
            var image = UiBuild.AddButton("Button", _box, _font, Color.white, label, Mathf.RoundToInt(ButtonFontCss * RuneUiKit.Scale), onClick);
            SetSkin(image, RuneUiKit.LoadBoxSprite(SkinPath, layer));
            var button = image.GetComponent<Button>();
            UiBuild.SetButtonColors(button, Color.white);
            return button;
        }

        // right에 오른쪽 끝을 맞춰 놓고, 다음 버튼의 오른쪽 끝을 돌려준다. 버튼 폭은 글자 길이에 맞춘다.
        private float PlaceFooter(Button button, float right, float height)
        {
            float s = RuneUiKit.Scale;
            float width = button.GetComponentInChildren<Text>().preferredWidth + ButtonPadCss * 2f * s;
            Place((RectTransform)button.transform, right - width, _y, width, height);
            return right - width - RowGapCss * s;
        }

        private void AskSurrender()
        {
            UiConfirmWindow.Show((RectTransform)transform.parent, _font, "정말 항복할까요?",
                "이번 대전은 패배로 기록됩니다.", "항복하기", true, () =>
                {
                    Close();
                    _onSurrender?.Invoke();
                });
        }

        // 프로토타입처럼 확인 없이 바로 나간다.
        private void Leave()
        {
            Close();
            _onLeave?.Invoke();
        }

        private void AskDeckReset()
        {
            UiConfirmWindow.Show((RectTransform)transform.parent, _font, "덱 초기화",
                "직접 구성한 덱이 기본 덱(26장)으로 바뀝니다. 되돌릴 수 없습니다.", "덱 되돌리기", true, () =>
                {
                    PlayerDeckStore.ResetToDefault();
                    _onDeckReset?.Invoke();
                });
        }

        private void Refresh()
        {
            foreach (var refresh in _refreshers)
            {
                refresh();
            }
        }

        private void Close()
        {
            Destroy(gameObject);
        }

        private Text AddText(RectTransform parent, int size, Color color, FontStyle style, TextAnchor anchor)
        {
            var text = UiBuild.AddText("Text", parent, _font, size, color, style, anchor);
            text.raycastTarget = false;
            return text;
        }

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
