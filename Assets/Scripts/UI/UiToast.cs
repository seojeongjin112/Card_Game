using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 화면 아래쪽에 잠깐 떴다 사라지는 안내 글(덱에 못 넣는 이유 등). 새 글이 오면 이전 글을 바로 바꿔 보여 준다.
    // RuneUI 토스트 그림이 있으면 프로토타입처럼 흰(일반)·초록(성공)·빨강(경고) 상자에 글 길이만큼의 폭으로 띄운다.
    public class UiToast : MonoBehaviour
    {
        public enum Kind
        {
            Normal,
            Success,
            Warning
        }

        [SerializeField] private string[] _skinPaths = { "컴포넌트/토스트_일반", "컴포넌트/토스트_성공", "컴포넌트/토스트_경고" };
        [SerializeField] private string _skinLayer = "toast_배경";
        [SerializeField] private Color[] _skinTextColors =
        {
            new Color(0.067f, 0.067f, 0.067f, 1f),
            Color.white,
            Color.white
        };

        // 프로토타입 CSS(1440 기준): 글자 15px, 좌우 여백 20px, 그림자 5px 5px rgba(0,0,0,.4).
        [SerializeField] private float _skinFontCss = 15f;
        [SerializeField] private float _skinPaddingCss = 20f;
        [SerializeField] private float _skinShadowCss = 5f;
        [SerializeField] private Color _skinShadowColor = new Color(0f, 0f, 0f, 0.4f);

        private CanvasGroup _group;
        private Image _image;
        private Outline _outline;
        private Shadow _shadow;
        private Text _text;
        private Color _plainTextColor;
        private int _plainFontSize;
        private float _top;
        private float _plainWidth;
        private float _height;
        private float _clock = -1f;
        private float _seconds;
        private float _fadeSeconds;

        public static UiToast Create(RectTransform stage, Font font, float top, float width, float seconds, float fadeSeconds)
        {
            const float height = 64f;
            var image = UiBuild.AddImage("Toast", stage, new Color(0.02f, 0.09f, 0.07f, 0.96f));
            UiBuild.Place(image.rectTransform, (UiBuild.StageWidth - width) / 2f, top, width, height);
            image.raycastTarget = false;
            UiBuild.AddOutline(image, new Color(1f, 0.82f, 0.25f, 1f), new Vector2(3f, 3f));
            var outline = image.GetComponent<Outline>();

            var toast = image.gameObject.AddComponent<UiToast>();
            toast._image = image;
            toast._outline = outline;
            toast._top = top;
            toast._plainWidth = width;
            toast._height = height;
            toast._group = image.gameObject.AddComponent<CanvasGroup>();
            toast._group.alpha = 0f;
            toast._group.blocksRaycasts = false;
            toast._text = UiBuild.AddText("Text", image.rectTransform, font, 24, new Color(0.957f, 0.945f, 0.91f, 1f), FontStyle.Bold, TextAnchor.MiddleCenter);
            UiBuild.Stretch(toast._text.rectTransform);
            toast._plainTextColor = toast._text.color;
            toast._plainFontSize = toast._text.fontSize;
            toast._seconds = seconds;
            toast._fadeSeconds = fadeSeconds;
            return toast;
        }

        public void Show(string message)
        {
            Show(message, Kind.Normal);
        }

        public void Show(string message, Kind kind)
        {
            _text.text = message;
            ApplySkin(kind);

            // 경고는 오류음, 성공은 알림음으로 알려 준다. 일반 안내는 조용히 뜬다.
            if (kind == Kind.Warning)
            {
                Core.GameAudio.Play(Core.SoundId.UiError);
            }
            else if (kind == Kind.Success)
            {
                Core.GameAudio.Play(Core.SoundId.UiNotify);
            }
            _clock = 0f;
            transform.SetAsLastSibling();
        }

        // 그림이 없으면 처음 만든 모양(어두운 상자, 금색 테두리, 고정 폭)으로 둔다.
        private void ApplySkin(Kind kind)
        {
            int index = (int)kind;
            var sprite = index < _skinPaths.Length ? RuneUiKit.LoadBoxSprite(_skinPaths[index], _skinLayer) : null;
            if (sprite == null)
            {
                _text.color = _plainTextColor;
                _text.fontSize = _plainFontSize;
                UiBuild.Place(_image.rectTransform, (UiBuild.StageWidth - _plainWidth) / 2f, _top, _plainWidth, _height);
                return;
            }

            _image.sprite = sprite;
            _image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            _image.color = Color.white;
            if (_outline != null)
            {
                _outline.enabled = false;
            }

            if (_shadow == null)
            {
                _shadow = gameObject.AddComponent<Shadow>();
                float distance = _skinShadowCss * RuneUiKit.Scale;
                _shadow.effectDistance = new Vector2(distance, -distance);
                _shadow.effectColor = _skinShadowColor;
            }

            _text.color = index < _skinTextColors.Length ? _skinTextColors[index] : _plainTextColor;
            _text.fontSize = Mathf.RoundToInt(_skinFontCss * RuneUiKit.Scale);
            float width = _text.preferredWidth + _skinPaddingCss * 2f * RuneUiKit.Scale;
            UiBuild.Place(_image.rectTransform, (UiBuild.StageWidth - width) / 2f, _top, width, _height);
        }

        private void Update()
        {
            if (_clock < 0f)
            {
                return;
            }

            _clock += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Clamp01(_clock / _fadeSeconds);
            float fadeOut = Mathf.Clamp01((_seconds - _clock) / _fadeSeconds);
            _group.alpha = Mathf.Min(fadeIn, fadeOut);
            if (_clock >= _seconds)
            {
                _clock = -1f;
                _group.alpha = 0f;
            }
        }
    }
}
