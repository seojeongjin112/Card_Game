using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 홈 대표 카드의 족보 캐릭터. 화면을 열 때마다 무작위 캐릭터가 나오고, 누르면 무작위 대사 말풍선이 뜬다.
    // 말풍선은 카드가 돌아도 따라 돌지 않도록 카드 바깥에 둔다.
    public class UiAceCharacter : MonoBehaviour
    {
        private const int CharacterCount = 10;

        [SerializeField] private string _folder = "RuneUI/족보/";
        [SerializeField] private float _characterPadding = 16f;
        [SerializeField] private float _bubbleMaxWidth = 520f;
        [SerializeField] private float _bubbleScale = 0.62f;
        [SerializeField] private float _bubbleOverlap = 90f;
        [SerializeField] private float _showSeconds = 2.2f;
        [SerializeField] private float _popSeconds = 0.2f;
        [SerializeField] private float _popOvershoot = 0.18f;

        private UiAceCard _card;
        private Image _bubble;
        private int _line = -1;
        private float _clock = -1f;

        public void Initialize(UiAceCard card, RectTransform face, RectTransform shine)
        {
            var character = AddImage("AceCharacter", face);
            UiBuild.Stretch(character.rectTransform);
            character.rectTransform.offsetMin = Vector2.one * _characterPadding;
            character.rectTransform.offsetMax = -Vector2.one * _characterPadding;
            character.preserveAspect = true;
            character.sprite = Resources.Load<Sprite>(_folder + "char_" + Random.Range(0, CharacterCount));
            character.enabled = character.sprite != null;

            // 마우스를 따라다니는 빛이 캐릭터 위에 그려지게 한다.
            shine.SetAsLastSibling();

            var hero = (RectTransform)card.transform;
            _bubble = AddImage("AceBubble", (RectTransform)hero.parent);
            var rect = _bubble.rectTransform;
            rect.anchorMin = rect.anchorMax = hero.anchorMin;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = hero.anchoredPosition + Vector2.down * (hero.rect.height / 2f - _bubbleOverlap);
            _bubble.gameObject.SetActive(false);

            _card = card;
            _card.Clicked += Speak;
        }

        private void OnDestroy()
        {
            if (_card != null)
            {
                _card.Clicked -= Speak;
            }
        }

        public void Speak()
        {
            // 같은 대사가 연달아 나오면 안 바뀐 것처럼 보이므로 직전 것은 빼고 고른다.
            int next = Random.Range(0, _line < 0 ? CharacterCount : CharacterCount - 1);
            _line = _line >= 0 && next >= _line ? next + 1 : next;

            var sprite = Resources.Load<Sprite>(_folder + "bubble_" + _line);
            if (sprite == null)
            {
                return;
            }

            _bubble.sprite = sprite;
            var size = sprite.rect.size * _bubbleScale;
            _bubble.rectTransform.sizeDelta = size * Mathf.Min(1f, _bubbleMaxWidth / size.x);
            _bubble.rectTransform.SetAsLastSibling();
            _bubble.gameObject.SetActive(true);
            _clock = 0f;
            Apply();
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float dt)
        {
            if (_clock < 0f)
            {
                return;
            }

            _clock += dt;
            if (_clock >= _showSeconds)
            {
                _clock = -1f;
                _bubble.gameObject.SetActive(false);
                return;
            }

            Apply();
        }

        private void Apply()
        {
            float k = Mathf.Clamp01(_clock / _popSeconds);
            _bubble.rectTransform.localScale = Vector3.one * (k + Mathf.Sin(k * Mathf.PI) * _popOvershoot);
        }

        private static Image AddImage(string name, RectTransform parent)
        {
            var image = UiBuild.AddImage(name, parent, Color.white);
            image.gameObject.layer = parent.gameObject.layer;
            image.raycastTarget = false;
            return image;
        }
    }
}
