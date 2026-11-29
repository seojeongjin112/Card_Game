using System;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    public class BattleResultView : MonoBehaviour
    {
        [SerializeField] private Button _settleButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Text _nextLabel;
        [SerializeField] private Text _message;
        [SerializeField] private string _winFormat = "승리! 상대에게 {0} 피해 (상대: {1} · {2}점)";
        [SerializeField] private string _loseFormat = "패배... {0} 피해를 받았다 (상대: {1} · {2}점)";
        [SerializeField] private string _drawFormat = "무승부 (상대: {0} · {1}점)";
        [SerializeField] private string _victoryMessage = "전투 승리!";
        [SerializeField] private string _defeatMessage = "전투 패배";
        [SerializeField] private string _nextRoundLabel = "다음 라운드";
        [SerializeField] private string _restartLabel = "새 게임";
        [SerializeField] private string _cappedFormat = " · 차이 {0} → 상한 {1}";
        [SerializeField] private string _kickerFormat = " · 동점 → {0}";

        public event Action SettleClicked;
        public event Action NextClicked;

        private void OnEnable()
        {
            _settleButton.onClick.AddListener(HandleSettleClicked);
            _nextButton.onClick.AddListener(HandleNextClicked);
        }

        private void OnDisable()
        {
            _settleButton.onClick.RemoveListener(HandleSettleClicked);
            _nextButton.onClick.RemoveListener(HandleNextClicked);
        }

        public void ShowRoundStart()
        {
            _message.text = string.Empty;
            _settleButton.gameObject.SetActive(true);
            _settleButton.interactable = false;
            _nextButton.gameObject.SetActive(false);
        }

        public void SetSettleAvailable(bool available)
        {
            _settleButton.interactable = available;
        }

        public void ShowRoundResult(BattleOutcome outcome, PokerHandResult enemyHand, bool isOver, BattleWinner finalWinner)
        {
            ShowRoundResult(outcome, enemyHand, isOver, finalWinner, null);
        }

        // 피해가 상한에 걸렸거나 키커로 갈렸으면 그 사유를 결과 문구 뒤에 붙인다.
        public void ShowRoundResult(BattleOutcome outcome, PokerHandResult enemyHand, bool isOver, BattleWinner finalWinner,
            EffectBattleCoordinator.DamageCalc? damage)
        {
            _message.text = BuildRoundMessage(outcome, enemyHand) + BuildDamageNote(outcome, damage);
            if (isOver)
            {
                _message.text += "\n" + (finalWinner == BattleWinner.Player ? _victoryMessage : _defeatMessage);
            }

            _settleButton.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(true);
            _nextLabel.text = isOver ? _restartLabel : _nextRoundLabel;
        }

        // 결과 화면의 버튼처럼 다른 곳에서 "다음"과 같은 동작을 시켜야 할 때 쓴다.
        public void TriggerNext()
        {
            HandleNextClicked();
        }

        private string BuildRoundMessage(BattleOutcome outcome, PokerHandResult enemyHand)
        {
            switch (outcome.Winner)
            {
                case BattleWinner.Player:
                    return string.Format(_winFormat, outcome.Damage, enemyHand.Name, enemyHand.Score);
                case BattleWinner.Enemy:
                    return string.Format(_loseFormat, outcome.Damage, enemyHand.Name, enemyHand.Score);
                default:
                    return string.Format(_drawFormat, enemyHand.Name, enemyHand.Score);
            }
        }

        private string BuildDamageNote(BattleOutcome outcome, EffectBattleCoordinator.DamageCalc? damage)
        {
            if (outcome.Winner == BattleWinner.Draw || !damage.HasValue)
            {
                return string.Empty;
            }

            var calc = damage.Value;
            if (calc.IsKicker)
            {
                return string.Format(_kickerFormat, UiTieBreakText.Format(calc.TieBreak));
            }

            return calc.IsCapped ? string.Format(_cappedFormat, calc.Raw, calc.Cap) : string.Empty;
        }

        private void HandleSettleClicked()
        {
            SettleClicked?.Invoke();
        }

        private void HandleNextClicked()
        {
            NextClicked?.Invoke();
        }
    }
}
