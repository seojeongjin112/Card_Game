using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Poker_Card
{
    public class PokerHandView : MonoBehaviour
    {
        [SerializeField] private PokerCardDatabase _database;
        [SerializeField] private PokerCardSlot[] _slots;
        [SerializeField] private PokerSubmitButton _submitButton;
        [SerializeField] private PokerRerollButton _rerollButton;
        [SerializeField] private int _maxSelectCount = 5;
        [SerializeField] private int _rerollsPerRound = 1;

        // 리롤 한 번에 바꿀 수 있는 최대 장수. 7장을 다 바꾸면 사실상 새로 뽑기라서 3장으로 묶는다.
        [SerializeField] private int _maxRerollCards = 3;
        [SerializeField] private float _dealStagger = 0.07f;
        [SerializeField] private float _hopStagger = 0.06f;

        private PokerDeck _deck;
        private PokerHandSelection _selection;
        private PokerRerollCounter _rerollCounter;
        private List<PokerCardData> _hand = new List<PokerCardData>();
        private bool _hasDealt;
        private readonly List<int> _rerollMarks = new List<int>();
        private bool _isSubmitted;
        private bool _isRerollMode;
        private bool _isLocked;

        public event Action<IReadOnlyList<PokerCardData>> HandSubmitted;
        public event Action SubmitCancelled;

        // 선택·리롤·제출 등 화면에 보이는 상태가 바뀔 때마다 알린다. 도구 줄처럼 현재 상태를 따라 보여 주는 쪽이 쓴다.
        public event Action Changed;

        public int HandCount => _slots.Length;
        public int MaxSelectCount => _maxSelectCount;
        // 다른 화면의 OnEnable이 이 클래스의 Awake보다 먼저 불릴 수 있어서, 준비 전에는 0장으로 돌려준다.
        public int SelectedCount => _selection != null ? _selection.Count : 0;

        public bool IsSubmitted => _isSubmitted;
        public bool IsRerollMode => _isRerollMode;
        public int RerollsRemaining => _rerollCounter != null ? _rerollCounter.Remaining : 0;
        public int RerollMarkedCount => _rerollMarks.Count;
        public int MaxRerollCards => _maxRerollCards;
        public IReadOnlyList<PokerCardData> Hand => _hand;

        // 패 7장 중 가장 센 5장을 골라 선택 상태로 만든다. 제출·정산 중이거나 리롤 모드일 때는 아무것도 하지 않는다.
        public bool SelectBest(PokerBestHandChooser chooser)
        {
            if (_isSubmitted || _isLocked || _isRerollMode || _hand.Count < _maxSelectCount)
            {
                return false;
            }

            var best = chooser.Choose(_hand);
            _selection.Clear();
            for (int i = 0; i < _hand.Count; i++)
            {
                for (int k = 0; k < best.Cards.Count; k++)
                {
                    if (ReferenceEquals(best.Cards[k], _hand[i]))
                    {
                        _selection.TryToggle(i);
                        break;
                    }
                }
            }

            return true;
        }

        public IReadOnlyList<PokerCardData> GetSelectedCards()
        {
            return _selection != null ? CollectSelectedCards() : new List<PokerCardData>();
        }

        private void Awake()
        {
            _deck = new PokerDeck(_database.Cards);
            _selection = new PokerHandSelection(_maxSelectCount);
            _rerollCounter = new PokerRerollCounter(_rerollsPerRound);

            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Initialize(i);
            }
        }

        private void OnEnable()
        {
            _selection.SelectionChanged += RefreshView;
            _submitButton.Clicked += OnSubmitButtonClicked;
            _rerollButton.Clicked += OnRerollButtonClicked;
            foreach (var slot in _slots)
            {
                slot.Clicked += OnSlotClicked;
            }
        }

        private void OnDisable()
        {
            _selection.SelectionChanged -= RefreshView;
            _submitButton.Clicked -= OnSubmitButtonClicked;
            _rerollButton.Clicked -= OnRerollButtonClicked;
            foreach (var slot in _slots)
            {
                slot.Clicked -= OnSlotClicked;
            }
        }

        // 이어하기로 패를 먼저 받았다면 첫 무작위 배분은 건너뛴다(어느 Start가 먼저 불릴지 정해져 있지 않다).
        private void Start()
        {
            if (!_hasDealt)
            {
                Deal();
            }
        }

        // 이어하기: 저장해 둔 7장을 그대로 나눠 준다. 리롤 횟수는 라운드 시작 상태로 돌아간다.
        public void SetHand(IReadOnlyList<PokerCardData> hand)
        {
            _hasDealt = true;
            _deck.Reset();
            _rerollCounter.Reset();
            _isSubmitted = false;
            _isRerollMode = false;
            _rerollMarks.Clear();
            _isLocked = false;
            _selection.Clear();

            _hand = new List<PokerCardData>(hand);
            for (int i = 0; i < _slots.Length && i < _hand.Count; i++)
            {
                _slots[i].SetSprite(_hand[i].Sprite);
                _slots[i].PlayDeal(i * _dealStagger);
            }

            RefreshView();
        }

        // 에디터에서 우클릭 메뉴로 다시 나눠 보며 그림과 문양·숫자가 맞는지 확인하기 위해 둔다. 플레이 중에만 동작한다.
        [ContextMenu("Deal")]
        public void Deal()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            bool wasSubmitted = _isSubmitted;
            _hasDealt = true;

            _deck.Reset();
            _rerollCounter.Reset();
            _isSubmitted = false;
            _isRerollMode = false;
            _rerollMarks.Clear();
            _isLocked = false;
            _selection.Clear();

            _hand = _deck.DrawHand(_slots.Length);
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].SetSprite(_hand[i].Sprite);
                _slots[i].PlayDeal(i * _dealStagger);
            }

            RefreshView();

            // 제출 중에 다시 나누면 결과 표시도 지워야 하므로 취소와 같은 알림을 보낸다.
            if (wasSubmitted)
            {
                SubmitCancelled?.Invoke();
            }
        }

        // 낸 카드가 왼쪽부터 차례로 한 번씩 튄다. 낸 카드가 아닌 것은 가만히 둔다.
        public void HopSelected()
        {
            int order = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_selection.IsSelected(i))
                {
                    _slots[i].PlayHop(order * _hopStagger);
                    order++;
                }
            }
        }

        // 패는 그대로 두고 나눠 주는 연출만 다시 보여 준다.
        public void ReplayDeal(float delay = 0f)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].PlayDeal(delay + i * _dealStagger);
            }
        }

        private void OnSlotClicked(int index)
        {
            // 제출 중에는 선택을 바꾸지 못하게 하고, 바꾸려면 먼저 제출을 취소해야 한다.
            if (_isSubmitted)
            {
                return;
            }

            if (_isRerollMode)
            {
                ToggleRerollMark(index);
                return;
            }

            // 6장째처럼 고를 수 없는 경우에는 바뀌지 않으므로 소리도 내지 않는다.
            if (_selection.TryToggle(index))
            {
                GameAudio.Play(_selection.IsSelected(index) ? SoundId.CardSelect : SoundId.CardDeselect);
            }
        }

        private void OnRerollButtonClicked()
        {
            if (_isSubmitted)
            {
                return;
            }

            if (!_isRerollMode && _rerollCounter.Remaining <= 0)
            {
                return;
            }

            _isRerollMode = !_isRerollMode;
            _rerollMarks.Clear();
            if (_isRerollMode)
            {
                GameAudio.Play(SoundId.CardRerollMark);
            }

            RefreshView();
        }

        // 프로토타입처럼 리롤 모드에서는 바꿀 카드를 표시만 하고, "리롤 실행"을 눌러야 한 번에 바꾼다. 최대 3장까지 표시한다.
        private void ToggleRerollMark(int index)
        {
            if (_rerollMarks.Remove(index))
            {
                GameAudio.Play(SoundId.CardDeselect);
                RefreshView();
                return;
            }

            if (_rerollMarks.Count >= _maxRerollCards)
            {
                GameAudio.Play(SoundId.UiError);
                return;
            }

            _rerollMarks.Add(index);
            GameAudio.Play(SoundId.CardRerollMark);
            RefreshView();
        }

        // 표시한 카드를 덱에서 새로 뽑은 카드로 한 번에 바꾸고 리롤 횟수를 1 쓴다.
        public void RunReroll()
        {
            if (!_isRerollMode || _rerollMarks.Count == 0 || _isSubmitted || _deck.RemainingCount < _rerollMarks.Count
                || !_rerollCounter.TryConsume())
            {
                return;
            }

            GameAudio.Play(SoundId.CardRerollRun);
            foreach (int index in _rerollMarks)
            {
                if (!_deck.TryDraw(out PokerCardData replacement))
                {
                    break;
                }

                _hand[index] = replacement;
                _slots[index].PlayFlipTo(replacement.Sprite);
                _selection.Remove(index);
            }

            _isRerollMode = false;
            _rerollMarks.Clear();
            RefreshView();
        }

        // 정산이 끝난 뒤에는 제출을 취소할 수 없도록 막는다. 다음 라운드의 Deal에서 풀린다.
        public void SetLocked(bool locked)
        {
            _isLocked = locked;
            RefreshView();
        }

        private void OnSubmitButtonClicked()
        {
            if (_isLocked)
            {
                return;
            }

            if (_isSubmitted)
            {
                _isSubmitted = false;
                RefreshView();
                SubmitCancelled?.Invoke();
                return;
            }

            if (_selection.Count != _maxSelectCount)
            {
                return;
            }

            _isRerollMode = false;
            _rerollMarks.Clear();
            _isSubmitted = true;
            RefreshView();
            HandSubmitted?.Invoke(CollectSelectedCards());
        }

        private List<PokerCardData> CollectSelectedCards()
        {
            var selected = new List<PokerCardData>(_maxSelectCount);
            for (int i = 0; i < _hand.Count; i++)
            {
                if (_selection.IsSelected(i))
                {
                    selected.Add(_hand[i]);
                }
            }

            return selected;
        }

        private void RefreshView()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                bool selected = _selection.IsSelected(i);
                _slots[i].SetSelected(selected);
                // 제출 중에는 제출에서 빠진 카드를 어둡게 해서 잠긴 상태가 눈에 보이게 한다.
                _slots[i].SetDimmed(_isSubmitted && !selected);
                // 프로토타입 rr: 표시한 카드만 노랗게 물들고 기운다.
                _slots[i].SetRerollMode(_isRerollMode && _rerollMarks.Contains(i));
            }

            _submitButton.SetState(_selection.Count == _maxSelectCount, _isSubmitted, _isLocked);
            _rerollButton.SetState(
                _rerollCounter.Remaining,
                _rerollCounter.MaxCount,
                _isRerollMode,
                !_isSubmitted && _rerollCounter.Remaining > 0);

            Changed?.Invoke();
        }
    }
}
