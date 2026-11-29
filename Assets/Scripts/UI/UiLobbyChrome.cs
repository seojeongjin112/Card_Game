using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 로비 화면(시작 화면, 카드 화면)이 함께 쓰는 위쪽 줄과 아래쪽 탭 줄. 프로토타입의 topbar / tabbar를 따랐다.
    public static class UiLobbyChrome
    {
        public const float TopBarHeight = 84f;
        public const float TabBarHeight = 96f;
        private const float Overflow = 1500f;
        private const float TabWidth = 384f;

        private static readonly Color BarColor = new Color(0.008f, 0.045f, 0.035f, 0.94f);
        private static readonly Color LineColor = new Color(0.18f, 0.34f, 0.29f, 1f);
        private static readonly Color LogoColor = new Color(0.56f, 0.63f, 0.6f, 1f);
        private static readonly Color MutedColor = new Color(0.62f, 0.76f, 0.7f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color GrayButton = new Color(0.247f, 0.298f, 0.278f, 1f);

        // RuneUI 그림 (배경만 입히고 글자와 배치는 그대로). 정적 도우미라 직렬화 대신 상수로 둔다.
        private const string HeaderPath = "컴포넌트/상단_헤더";
        private const string TabBarPath = "컴포넌트/하단_탭바";
        private const float ButtonShadowCss = 4f;
        private static readonly Color SettingsShadowColor = new Color(0.133f, 0.165f, 0.153f, 1f);
        private static readonly Color MuteShadowColor = new Color(0.561f, 0.165f, 0.09f, 1f);
        private const string SettingsLabel = "설정";
        private const string SoundGlyph = "♪";
        private const string MutedGlyph = "×";
        private const float SettingsButtonWidth = 76f;
        private const float MuteButtonWidth = 56f;
        private const float HeaderButtonGap = 20f;

        public static string[] TabIds { get; } = { "home", "cards", "deck" };
        public static string[] TabLabels { get; } = { "홈", "카드", "덱" };
        private static readonly string[] TabScenes = { "Title", "Cards", "Deck" };

        // 탭 번호에 해당하는 씬 이름. 모든 로비 화면이 같은 표를 쓰므로 한곳에 둔다.
        public static string GetSceneName(string tabId)
        {
            int index = System.Array.IndexOf(TabIds, tabId);
            return index >= 0 ? TabScenes[index] : null;
        }

        // 왼쪽에 RUNE DUEL 로고와 화면 이름(있으면 금색), 오른쪽에 버튼 하나(있으면)를 둔 위쪽 줄을 만든다.
        public static void BuildTopBar(RectTransform stage, Font font, string logoWord, string logoSub, string pageLabel, string buttonLabel, UnityEngine.Events.UnityAction onButton)
        {
            // 로비 화면(홈·카드·덱)은 모두 이 윗줄을 만든다. 같은 곡이면 이어서 나오므로 탭을 옮겨도 음악이 끊기지 않는다.
            Core.GameAudio.PlayMusic(Core.MusicId.Lobby);

            var bar = UiBuild.AddImage("TopBar", stage, BarColor);
            UiBuild.Place(bar.rectTransform, -Overflow, 0f, UiBuild.StageWidth + Overflow * 2f, TopBarHeight);
            SetSkin(bar, RuneUiKit.LoadBoxSprite(HeaderPath, "hd_배경"));
            var line = UiBuild.AddImage("TopLine", stage, LineColor);
            UiBuild.Place(line.rectTransform, -Overflow, TopBarHeight, UiBuild.StageWidth + Overflow * 2f, 3f);

            float x = 56f;
            foreach (char letter in logoWord)
            {
                if (letter != ' ')
                {
                    var text = UiBuild.AddText("Logo", stage, font, 40, LogoColor, FontStyle.Bold, TextAnchor.MiddleCenter);
                    text.text = letter.ToString();
                    UiBuild.Place(text.rectTransform, x, 14f, 36f, 56f);
                    UiBuild.AddShadow(text, new Color(0f, 0f, 0f, 0.6f), new Vector2(3f, -3f));
                }

                x += letter == ' ' ? 18f : 34f;
            }

            var sub = UiBuild.AddText("LogoSub", stage, font, 20, MutedColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            sub.text = logoSub;
            UiBuild.Place(sub.rectTransform, x + 12f, 30f, 100f, 28f);
            x += 12f + sub.preferredWidth + 24f;

            if (!string.IsNullOrEmpty(pageLabel))
            {
                var page = UiBuild.AddText("PageLabel", stage, font, 22, GoldColor, FontStyle.Bold, TextAnchor.MiddleLeft);
                page.text = pageLabel;
                UiBuild.Place(page.rectTransform, x, 28f, 200f, 30f);
            }

            // 오른쪽 끝부터: 설정 버튼, 음소거 버튼, (있으면) 화면별 버튼 순서로 왼쪽으로 놓는다(프로토타입 헤더).
            float right = UiBuild.StageWidth - 56f;
            var settings = AddHeaderButton(stage, font, SettingsLabel, "hdSet_hd-set_배경", SettingsShadowColor,
                () => UiSettingsWindow.Open(stage, font, ReloadScene));
            right = PlaceHeaderButton(settings, right, SettingsButtonWidth);

            Text muteLabel = null;
            var mute = AddHeaderButton(stage, font, string.Empty, "hdSnd_hd-snd_배경", MuteShadowColor, () =>
            {
                Core.GameAudioSettings.Muted = !Core.GameAudioSettings.Muted;
                muteLabel.text = Core.GameAudioSettings.Muted ? MutedGlyph : SoundGlyph;
            });
            muteLabel = mute.GetComponentInChildren<Text>();
            muteLabel.text = Core.GameAudioSettings.Muted ? MutedGlyph : SoundGlyph;
            right = PlaceHeaderButton(mute, right, MuteButtonWidth);

            if (!string.IsNullOrEmpty(buttonLabel))
            {
                var button = AddHeaderButton(stage, font, buttonLabel, "hdSet_hd-set_배경", SettingsShadowColor, onButton);
                PlaceHeaderButton(button, right, 120f);
            }
        }

        // 헤더 오른쪽 버튼: 에셋 그림(회색·빨강)에 아래 그림자. 그림이 이미 색을 가지므로 버튼 색조는 흰색 기준이다.
        private static Image AddHeaderButton(RectTransform stage, Font font, string label, string layer, Color shadowColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var button = UiBuild.AddButton("TopButton", stage, font, GrayButton, label, 22, onClick);
            if (SetSkin(button, RuneUiKit.LoadBoxSprite(HeaderPath, layer)))
            {
                UiBuild.SetButtonColors(button.GetComponent<Button>(), Color.white);
                var shadow = button.gameObject.AddComponent<Shadow>();
                shadow.effectDistance = new Vector2(0f, -ButtonShadowCss * RuneUiKit.Scale);
                shadow.effectColor = shadowColor;
            }

            return button;
        }

        // right에 오른쪽 끝을 맞춰 놓고, 다음 버튼이 놓일 오른쪽 끝을 돌려준다.
        private static float PlaceHeaderButton(Image button, float right, float width)
        {
            UiBuild.Place(button.rectTransform, right - width, 20f, width, 46f);
            return right - width - HeaderButtonGap;
        }

        // 덱을 기본으로 되돌렸으면 지금 화면을 다시 열어 새 덱을 보여 준다.
        private static void ReloadScene()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        // 아래쪽 탭 줄. 지금 화면의 탭은 금색 글자와 위쪽 금색 띠로 표시하고, 다른 탭을 누르면 onSelect가 불린다.
        public static void BuildTabBar(RectTransform stage, Font font, string activeId, Action<string> onSelect)
        {
            float top = UiBuild.StageHeight - TabBarHeight;
            var bar = UiBuild.AddImage("TabBar", stage, BarColor);
            UiBuild.Place(bar.rectTransform, -Overflow, top, UiBuild.StageWidth + Overflow * 2f, TabBarHeight + Overflow);
            var line = UiBuild.AddImage("TabLine", stage, LineColor);
            UiBuild.Place(line.rectTransform, -Overflow, top, UiBuild.StageWidth + Overflow * 2f, 3f);

            // 탭 줄 그림에는 위쪽 테두리가 들어 있어서 따로 그린 선은 끈다.
            if (SetSkin(bar, RuneUiKit.LoadBoxSprite(TabBarPath, "tabbar_배경")))
            {
                line.enabled = false;
            }

            var indicator = RuneUiKit.LoadBoxSprite(TabBarPath, "tab-ind_배경");

            float groupWidth = TabIds.Length * TabWidth;
            float left = (UiBuild.StageWidth - groupWidth) / 2f;
            for (int i = 0; i < TabIds.Length; i++)
            {
                string id = TabIds[i];
                bool active = id == activeId;
                var tab = UiBuild.AddImage("Tab_" + id, stage, Color.clear);
                UiBuild.Place(tab.rectTransform, left + i * TabWidth, top, TabWidth, TabBarHeight);
                var button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = tab;
                var colors = button.colors;
                colors.normalColor = Color.clear;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.06f);
                colors.pressedColor = new Color(1f, 1f, 1f, 0.12f);
                colors.selectedColor = Color.clear;
                button.colors = colors;
                if (!active)
                {
                    button.onClick.AddListener(() =>
                    {
                        Core.GameAudio.Play(Core.SoundId.UiTab);
                        onSelect(id);
                    });
                }

                var label = UiBuild.AddText("Label", tab.rectTransform, font, 26, active ? GoldColor : MutedColor, FontStyle.Bold, TextAnchor.MiddleCenter);
                label.text = TabLabels[i];
                UiBuild.Stretch(label.rectTransform);

                if (active)
                {
                    var marker = UiBuild.AddImage("ActiveLine", tab.rectTransform, GoldColor);
                    marker.raycastTarget = false;
                    marker.rectTransform.anchorMin = new Vector2(0f, 1f);
                    marker.rectTransform.anchorMax = new Vector2(1f, 1f);
                    marker.rectTransform.pivot = new Vector2(0.5f, 1f);
                    marker.rectTransform.sizeDelta = new Vector2(-48f, 5f);
                    marker.rectTransform.anchoredPosition = Vector2.zero;

                    // 에셋 표시줄은 탭 폭 전체를 덮는다.
                    if (SetSkin(marker, indicator))
                    {
                        marker.rectTransform.sizeDelta = new Vector2(0f, 5f * RuneUiKit.Scale);
                    }
                }
            }
        }

        // 그림이 있으면 Image에 입히고 원래 색 곱하기를 없앤다. 입혔는지 돌려준다.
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
