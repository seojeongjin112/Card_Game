using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    public class EnemyHandView : MonoBehaviour
    {
        [SerializeField] private Image[] _faces;
        [SerializeField] private Sprite _backSprite;

        [Header("상대 덱 더미 (RuneUI 카드 뒷면 더미 그림, 프로토타입 pile 두 겹 그림자)")]
        [SerializeField] private Image _deckPile;
        [SerializeField] private string _deckSkinPath = "컴포넌트/효과덱_더미";
        [SerializeField] private string _deckSkinLayer = "pile_배경";
        [SerializeField] private float _deckFirstShadowCss = 3f;
        [SerializeField] private Color _deckFirstShadowColor = new Color(0.031f, 0.125f, 0.098f, 1f);
        [SerializeField] private float _deckSecondShadowCss = 6f;
        [SerializeField] private Color _deckSecondShadowColor = new Color(0.024f, 0.094f, 0.071f, 1f);

        [Header("뒷면이 내려앉는 연출 (프로토타입 dealOp)")]
        [SerializeField] private Vector2 _dropOffset = new Vector2(0f, 80f);
        [SerializeField] private float _dropRotation = 20f;
        [SerializeField] private float _dropDuration = 0.45f;
        [SerializeField] private float _dropStagger = 0.07f;
        [SerializeField] private Vector4 _dropEase = new Vector4(0.2f, 1f, 0.4f, 1f);

        private Vector2[] _restPositions;
        private CanvasGroup[] _groups;
        private float _dropTime;
        private bool _dropping;

        // 점수판이 상대 카드를 같은 뒷면 그림으로 시작하도록 알려 준다.
        public Sprite BackSprite => _backSprite;

        private void Awake()
        {
            SkinDeckPile();
            _restPositions = new Vector2[_faces.Length];
            _groups = new CanvasGroup[_faces.Length];
            for (int i = 0; i < _faces.Length; i++)
            {
                _groups[i] = _faces[i].GetComponent<CanvasGroup>();
                if (_groups[i] == null)
                {
                    _groups[i] = _faces[i].gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        public void ShowBacks(float delay = 0f)
        {
            foreach (var face in _faces)
            {
                face.sprite = _backSprite;
                face.color = Color.white;
            }

            // 가로 정렬이 자리를 다시 잡는 순간과 겹치면 카드가 내려간 채 남으므로, 먼저 정렬을 끝내고 그 자리를 기준으로 삼는다.
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            for (int i = 0; i < _faces.Length; i++)
            {
                _restPositions[i] = _faces[i].rectTransform.anchoredPosition;
            }

            _dropTime = -delay;
            _dropping = true;
            ApplyDrop();
        }

        // 프로토타입은 상대 패를 위쪽 줄에서 공개하지 않는다("상대 전투 패 · 비공개"). 정산 때의 공개는 가운데 점수판이 맡는다.
        public void Reveal(IReadOnlyList<PokerCardData> hand, IReadOnlyList<PokerCardData> best)
        {
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        // 테스트가 시간을 직접 넘길 수 있게 Tick을 연다.
        public void Tick(float dt)
        {
            if (!_dropping)
            {
                return;
            }

            _dropTime += dt;
            ApplyDrop();
            if (_dropTime >= _dropDuration + _dropStagger * (_faces.Length - 1))
            {
                _dropping = false;
            }
        }

        // 카드마다 시간차를 두고, 위에서 기울어진 채 내려와 제자리에 앉는다.
        private void ApplyDrop()
        {
            for (int i = 0; i < _faces.Length; i++)
            {
                float k = Mathf.Clamp01((_dropTime - i * _dropStagger) / _dropDuration);
                float progress = UiEase.CubicBezier(_dropEase.x, _dropEase.y, _dropEase.z, _dropEase.w, k);
                float remain = 1f - progress;

                _faces[i].rectTransform.anchoredPosition = _restPositions[i] + _dropOffset * remain;
                _faces[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, _dropRotation * remain);
                _groups[i].alpha = _dropTime - i * _dropStagger <= 0f ? 0f : Mathf.Clamp01(progress);
            }
        }

        // 상대 덱 자리를 내 효과 덱과 같은 카드 뒷면 더미 그림으로 바꾼다. 연결이 없거나 그림이 없으면 그대로 둔다.
        private void SkinDeckPile()
        {
            var sprite = _deckPile != null ? RuneUiKit.LoadBoxSprite(_deckSkinPath, _deckSkinLayer) : null;
            if (sprite == null)
            {
                return;
            }

            _deckPile.sprite = sprite;
            _deckPile.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            _deckPile.color = Color.white;
            AddDeckShadow(_deckFirstShadowCss, _deckFirstShadowColor);
            AddDeckShadow(_deckSecondShadowCss, _deckSecondShadowColor);
        }

        private void AddDeckShadow(float css, Color color)
        {
            var shadow = _deckPile.gameObject.AddComponent<Shadow>();
            float distance = css * RuneUiKit.Scale;
            shadow.effectDistance = new Vector2(distance, -distance);
            shadow.effectColor = color;
        }
    }
}
