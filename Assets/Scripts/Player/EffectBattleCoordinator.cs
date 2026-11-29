using System;
using System.Collections.Generic;
using Core;
using Poker_Card;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Effect_Card
{
    // 효과 처리기들을 라운드 흐름(시작, 액티브 사용, 정산, 종료)에 맞춰 호출하는 조정자.
    // BattleController는 이 네 시점에서만 이 클래스를 부르면 된다.
    public class EffectBattleCoordinator
    {
        public enum ActiveUseResult
        {
            Used,
            Nullified,
            Unusable,
            NoMirrorTarget
        }

        public readonly struct SettleResult
        {
            public int PlayerScore { get; }
            public int EnemyScore { get; }
            public bool PlayerCrit { get; }
            public bool EnemyCrit { get; }
            public BattleOutcome Outcome { get; }

            // 점수가 어떻게 만들어졌는지 보여 주려고 치명타 적용 전 계산 내역과 그 라운드에 쓴 카드를 함께 담는다.
            public EffectScoreCalculator.Result PlayerDetail { get; }
            public EffectScoreCalculator.Result EnemyDetail { get; }
            public IReadOnlyList<EffectCardData> PlayerUsedCards { get; }
            public IReadOnlyList<EffectCardData> EnemyUsedCards { get; }
            public DamageCalc Damage { get; }

            public SettleResult(int playerScore, int enemyScore, bool playerCrit, bool enemyCrit, BattleOutcome outcome,
                EffectScoreCalculator.Result playerDetail, EffectScoreCalculator.Result enemyDetail,
                IReadOnlyList<EffectCardData> playerUsedCards, IReadOnlyList<EffectCardData> enemyUsedCards, DamageCalc damage)
            {
                Damage = damage;
                PlayerScore = playerScore;
                EnemyScore = enemyScore;
                PlayerCrit = playerCrit;
                EnemyCrit = enemyCrit;
                Outcome = outcome;
                PlayerDetail = playerDetail;
                EnemyDetail = enemyDetail;
                PlayerUsedCards = playerUsedCards;
                EnemyUsedCards = enemyUsedCards;
            }
        }

        // 쇼다운 피해가 어떻게 정해졌는지. 화면이 "차이 92 → 상한 50"이나 "동점 → 키커 K > Q"를 쓰는 데 쓴다.
        public readonly struct DamageCalc
        {
            // 상한을 적용하기 전 피해(점수 차, 또는 키커 승리의 고정 피해).
            public int Raw { get; }

            // 진 쪽 최대 HP로 정해지는 이번 쇼다운의 최대 피해. 무승부면 0.
            public int Cap { get; }
            public int Applied => Raw < Cap ? Raw : Cap;
            public bool IsCapped => Raw > Cap;

            // 점수가 같았는데 숫자·키커로 승부가 갈렸으면 Kind가 None이 아니다.
            public PokerHandComparer.TieBreak TieBreak { get; }
            public bool IsKicker => TieBreak.Kind != PokerHandComparer.TieBreakKind.None;

            public DamageCalc(int raw, int cap, PokerHandComparer.TieBreak tieBreak)
            {
                Raw = raw;
                Cap = cap;
                TieBreak = tieBreak;
            }
        }

        // 피해가 적용되기 전에 점수와 승패만 먼저 알린다. 연출이 "배너 → 충돌 → 피해" 순서로 이어 가는 데 쓴다.
        public readonly struct SettlePreview
        {
            public int PlayerScore { get; }
            public int EnemyScore { get; }
            public bool PlayerCrit { get; }
            public bool EnemyCrit { get; }
            public PokerHandResult PlayerHand { get; }
            public PokerHandResult EnemyHand { get; }
            public BattleWinner Winner { get; }
            public IReadOnlyList<EffectCardData> PlayerPassives { get; }
            public IReadOnlyList<EffectCardData> EnemyPassives { get; }

            // 치명타 배수를 곱하기 전의 점수. 점수판이 먼저 이 값까지 올라가고, 치명타가 터질 때 최종 점수로 바뀌는 데 쓴다.
            public int PlayerBaseScore { get; }
            public int EnemyBaseScore { get; }
            public DamageCalc Damage { get; }

            public SettlePreview(int playerScore, int enemyScore, bool playerCrit, bool enemyCrit,
                PokerHandResult playerHand, PokerHandResult enemyHand, BattleWinner winner,
                IReadOnlyList<EffectCardData> playerPassives, IReadOnlyList<EffectCardData> enemyPassives,
                int playerBaseScore, int enemyBaseScore, DamageCalc damage)
            {
                Damage = damage;
                PlayerBaseScore = playerBaseScore;
                EnemyBaseScore = enemyBaseScore;
                PlayerPassives = playerPassives;
                EnemyPassives = enemyPassives;
                PlayerScore = playerScore;
                EnemyScore = enemyScore;
                PlayerCrit = playerCrit;
                EnemyCrit = enemyCrit;
                PlayerHand = playerHand;
                EnemyHand = enemyHand;
                Winner = winner;
            }
        }

        private readonly BattleState _state;
        private readonly EffectCardDatabase _database;
        private readonly EffectRuleSet _ruleSet;
        private readonly EffectDeckRules _deckRules;
        private readonly EffectScoreCalculator _calculator;
        private readonly EffectDefenseHandler _defense;
        private readonly EffectDisruptHandler _disrupt;
        private readonly EffectUtilityHandler _utility;
        private readonly EffectSettlementHandler _settlement;
        private readonly EffectDrawModifiers _drawModifiers;
        private readonly EnemyEffectDrafter _enemyDrafter;

        // 정산이 끝난 뒤에는 다음 라운드가 시작될 때까지 액티브를 쓸 수 없다.
        private bool _roundSettled;

        public EffectSideContext Player { get; private set; }
        public EffectSideContext Enemy { get; private set; }
        public int Round { get; private set; }
        public bool IsRoundOpen => !_roundSettled;

        public float MaxHitRatio => _ruleSet.MaxHitRatio;

        // 화면이 폴링하지 않고 갱신되도록, 장착·사용·정산 등 보이는 상태가 바뀔 때마다 알린다.
        public event Action Changed;

        // 정산 직후 한 번. 사용한 카드 목록은 다음 라운드에 비워지므로 이 시점의 값을 복사해 넘긴다.
        public event Action<SettleResult> Settled;

        // 점수·승패가 정해진 직후, 피해가 적용되기 전에 한 번 알린다.
        public event Action<SettlePreview> ScoresResolved;

        // 전투 로그용. 상태가 바뀐 그 순간의 사건을 한 줄 재료로 알린다.
        public event Action<EffectLogEntry> Logged;

        public EffectBattleCoordinator(BattleState state, EffectCardDatabase database, EffectRuleSet ruleSet, bool enemyPrefersHighGrade)
        {
            _state = state;
            _database = database;
            _ruleSet = ruleSet;
            _deckRules = new EffectDeckRules(ruleSet);
            _calculator = new EffectScoreCalculator(ruleSet);
            _defense = new EffectDefenseHandler(ruleSet);
            _disrupt = new EffectDisruptHandler();
            _utility = new EffectUtilityHandler();
            _settlement = new EffectSettlementHandler(_defense);
            _drawModifiers = new EffectDrawModifiers(ruleSet);
            _enemyDrafter = new EnemyEffectDrafter(enemyPrefersHighGrade);

            StartNewBattle();
        }

        // 새 게임을 시작할 때마다 덱을 다시 뽑고 시작 카드를 나눠 준다. BattleState.Reset과 함께 부른다.
        public void StartNewBattle()
        {
            Round = 0;
            _roundSettled = false;
            Player = CreateSide(_state.Player);
            Enemy = CreateSide(_state.Enemy);
            Log(EffectLogKind.BattleStarted, true);
            Changed?.Invoke();
        }

        // 이어하기: 각 쪽 상태를 되살린 뒤 부른다. 라운드 시작 효과(지속 피해·폭풍·신속)는 저장 전에 이미 적용됐으므로 다시 돌리지 않는다.
        public void RestoreRound(int round)
        {
            Round = round;
            _roundSettled = false;
            Changed?.Invoke();
        }

        // 플레이어의 드래프트가 열렸으면 true. 선택은 UI가 Player.Draft로 이어 간다.
        public bool StartRound()
        {
            Round++;
            _roundSettled = false;
            StartRoundFor(Player);
            StartRoundFor(Enemy);

            CheckUndying(Player);
            CheckUndying(Enemy);

            _enemyDrafter.Draft(Enemy.Draft);
            bool draftOpen = Player.Draft.Open();
            Changed?.Invoke();
            return draftOpen;
        }

        public ActiveUseResult TryUseActive(bool isPlayer, EffectCardData card)
        {
            var self = isPlayer ? Player : Enemy;
            var opponent = isPlayer ? Enemy : Player;

            if (_roundSettled || !self.Tracker.CanUse(card))
            {
                return ActiveUseResult.Unusable;
            }

            // 복제할 카드가 없으면 거울을 쓴 것으로 치지 않아야 쿨타임이 걸리지 않는다.
            var effectiveCard = card;
            if (card.HasEffect(EffectKind.Mirror))
            {
                effectiveCard = _utility.GetMirrorTarget(self.Tracker);
                if (effectiveCard == null)
                {
                    return ActiveUseResult.NoMirrorTarget;
                }
            }

            self.Tracker.TryUse(card);

            var trap = _disrupt.ResolveActiveUse(effectiveCard, self.State, opponent.State, opponent.GetActivePassives());
            if (trap.Nullified)
            {
                Log(EffectLogKind.ActiveNullified, isPlayer, effectiveCard);
                Changed?.Invoke();
                return ActiveUseResult.Nullified;
            }

            _defense.ApplyActive(effectiveCard, self.State);
            var refitTarget = _utility.ApplyRefit(effectiveCard, card, self.Tracker);
            if (refitTarget != null)
            {
                Log(EffectLogKind.RefitReduced, isPlayer, refitTarget);
            }
            self.UsedThisRound.Add(effectiveCard);

            if (effectiveCard.Category.HasFlag(EffectCategory.Utility) || effectiveCard.Category.HasFlag(EffectCategory.Defense))
            {
                self.UtilityUses++;
            }

            bool recycled = _utility.TryRecycle(card, self.GetActivePassives(), self.Tracker);
            Log(EffectLogKind.ActiveUsed, isPlayer, effectiveCard);

            // 순환은 사용 연출 뒤에 "재사용 가능"을 알려야 해서 사용 로그 다음에 남긴다.
            if (recycled)
            {
                Log(EffectLogKind.Recycled, isPlayer, card);
            }
            Changed?.Invoke();
            return ActiveUseResult.Used;
        }

        public SettleResult Settle(PokerHandResult playerHand, PokerHandResult enemyHand)
        {
            var playerCalc = Calculate(Player, Enemy, playerHand);
            var enemyCalc = Calculate(Enemy, Player, enemyHand);

            bool playerCrit = RollCrit(playerCalc.CritChance);
            bool enemyCrit = RollCrit(enemyCalc.CritChance);
            int playerScore = playerCrit ? _calculator.ApplyCrit(playerCalc.FinalScore) : playerCalc.FinalScore;
            int enemyScore = enemyCrit ? _calculator.ApplyCrit(enemyCalc.FinalScore) : enemyCalc.FinalScore;

            // 점수가 같으면 족보 숫자·키커로 가리고, 그것까지 완전히 같을 때만 무승부다.
            var tieBreak = default(PokerHandComparer.TieBreak);
            var winner = playerScore > enemyScore ? BattleWinner.Player
                : enemyScore > playerScore ? BattleWinner.Enemy
                : BattleWinner.Draw;
            if (winner == BattleWinner.Draw)
            {
                tieBreak = PokerHandComparer.Break(playerHand, enemyHand);
                if (tieBreak.Sign != 0)
                {
                    winner = tieBreak.Sign > 0 ? BattleWinner.Player : BattleWinner.Enemy;
                }
            }

            var damage = GetDamage(winner, playerScore, enemyScore, tieBreak);
            ScoresResolved?.Invoke(new SettlePreview(playerScore, enemyScore, playerCrit, enemyCrit, playerHand, enemyHand, winner,
                playerCalc.ContributingPassives, enemyCalc.ContributingPassives, playerCalc.FinalScore, enemyCalc.FinalScore, damage));

            int totalDamage = 0;
            if (winner != BattleWinner.Draw)
            {
                bool playerWon = winner == BattleWinner.Player;
                var winnerSide = playerWon ? Player : Enemy;
                var loserSide = playerWon ? Enemy : Player;
                int shieldBefore = loserSide.State.Shield;
                var win = _settlement.ResolveWin(loserSide.State, damage.Applied,
                    winnerSide.UsedThisRound, loserSide.UsedThisRound);
                totalDamage = win.TotalDamage;
                LogDefense(!playerWon, win, shieldBefore);
            }

            // 반격 보너스는 "이번 라운드에 피해를 입었는가"로 정해지므로 피해를 입은 쪽만 0으로 돌아간다.
            Player.CounterBonus = _settlement.ResolveCounterBonus(Player.UsedThisRound, winner == BattleWinner.Enemy ? totalDamage : 0);
            Enemy.CounterBonus = _settlement.ResolveCounterBonus(Enemy.UsedThisRound, winner == BattleWinner.Player ? totalDamage : 0);

            _settlement.ApplyPassiveDots(Player.State, Enemy.State, Player.GetActivePassives());
            _settlement.ApplyPassiveDots(Enemy.State, Player.State, Enemy.GetActivePassives());

            CheckUndying(Player);
            CheckUndying(Enemy);

            // 치명타 줄이 결과 줄보다 먼저 쌓여야 최신순으로 볼 때 결과가 위에 온다.
            if (playerCrit)
            {
                Log(EffectLogKind.CriticalHit, true);
            }

            if (enemyCrit)
            {
                Log(EffectLogKind.CriticalHit, false);
            }

            if (damage.IsCapped)
            {
                Log(EffectLogKind.DamageCapped, winner == BattleWinner.Player, null, winner, damage.Raw, damage.Cap);
            }

            Log(EffectLogKind.Settled, true, null, winner, playerScore, enemyScore, totalDamage);

            _roundSettled = true;
            Changed?.Invoke();

            var result = new SettleResult(playerScore, enemyScore, playerCrit, enemyCrit,
                new BattleOutcome(winner, totalDamage), playerCalc, enemyCalc,
                Player.UsedThisRound.ToArray(), Enemy.UsedThisRound.ToArray(), damage);
            Settled?.Invoke(result);
            return result;
        }

        // 피해가 줄거나 막힌 이유를 남긴다. 아무 표시 없이 피해가 0이 되면 버그처럼 보이기 때문이다(프로토타입 applyDamage의 팝업들).
        private void LogDefense(bool targetIsPlayer, EffectSettlementHandler.WinResult win, int shieldBefore)
        {
            var defense = win.FirstDefense;
            if (defense.WasImmune)
            {
                Log(EffectLogKind.ImmuneBlocked, targetIsPlayer);
                return;
            }

            if (defense.ReductionPercent > 0f)
            {
                Log(EffectLogKind.DamageReduced, targetIsPlayer, null, BattleWinner.Draw, Mathf.RoundToInt(defense.ReductionPercent));
            }

            if (shieldBefore > 0 && win.Pierced)
            {
                Log(EffectLogKind.ShieldPierced, targetIsPlayer);
            }
            else if (defense.ShieldBroken)
            {
                Log(EffectLogKind.ShieldBroken, targetIsPlayer);
            }
        }

        // 상대 최대 HP 기준 상한. 쇼다운 준비 단계에서 "최대 몇까지 줄 수 있는지" 미리 보여 주는 데도 쓴다.
        public int GetDamageCap(bool targetIsEnemy)
        {
            var target = targetIsEnemy ? Enemy : Player;
            return Mathf.FloorToInt(target.State.MaxHp * _ruleSet.MaxHitRatio + 0.5f);
        }

        private DamageCalc GetDamage(BattleWinner winner, int playerScore, int enemyScore, PokerHandComparer.TieBreak tieBreak)
        {
            if (winner == BattleWinner.Draw)
            {
                return new DamageCalc(0, 0, tieBreak);
            }

            int raw = tieBreak.Kind != PokerHandComparer.TieBreakKind.None
                ? _ruleSet.KickerDamage
                : Mathf.Abs(playerScore - enemyScore);
            return new DamageCalc(raw, GetDamageCap(winner == BattleWinner.Player), tieBreak);
        }

        // 라운드가 끝났을 때 한 번 부른다. 쿨타임은 다음 턴이 시작될 때 줄어드므로 여기서는 화면만 갱신한다.
        public void EndRound()
        {
            Changed?.Invoke();
        }

        private EffectSideContext CreateSide(CombatantState state)
        {
            // 플레이어는 덱 화면에서 만든 덱으로, 상대는 규칙 안에서 무작위로 채운 덱으로 싸운다.
            bool isPlayerSide = state == _state.Player;
            var deck = isPlayerSide
                ? PlayerDeckStore.LoadForBattle(_database, _ruleSet)
                : _deckRules.BuildRandomDeck(_database.Cards);
            var inventory = new EffectInventory(deck, _deckRules);
            inventory.DealStarters(_ruleSet.StarterCount);

            // 인벤토리는 이 조정자와 수명이 같아서 구독을 따로 해제하지 않는다. 드래프트로 장착이 바뀔 때도 화면이 갱신된다.
            inventory.Changed += RaiseChanged;

            var side = new EffectSideContext(state, inventory, new EffectActiveTracker(inventory),
                new EffectDraft(inventory, _ruleSet));

            // 드래프트가 닫힌 것도 화면이 알아야 한다. 드래프트도 조정자와 수명이 같아 구독을 해제하지 않는다.
            side.Draft.Closed += RaiseChanged;

            // 한 번 쓴 액티브는 정체가 드러난다. 트래커도 조정자와 수명이 같아서 구독을 해제하지 않는다.
            side.Tracker.Used += card => side.RevealedActives.Add(card);

            // 이쪽이 플레이어인지는 연결된 전투 상태로 가린다. Player/Enemy 프로퍼티는 아직 대입되기 전이다.
            bool isPlayer = state == _state.Player;
            side.Draft.Picked += card => Log(EffectLogKind.Drafted, isPlayer, card, BattleWinner.Draw, inventory.Equipped.Count);
            return side;
        }

        // 폭풍 감소, 실드 소멸은 두 번째 라운드부터다. 첫 라운드는 아직 아무것도 걸려 있지 않다.
        private void StartRoundFor(EffectSideContext side)
        {
            side.Tracker.StartRound();
            side.UsedThisRound.Clear();
            side.UtilityUses = 0;
            side.State.SetImmune(false);
            side.State.SetPendingConfuse(false);

            if (Round > 1)
            {
                if (side.State.StormRounds > 0)
                {
                    side.State.TickStorm();
                }

                if (side.State.Shield > 0)
                {
                    side.State.ClearShield();
                }
            }

            var passives = side.GetActivePassives();
            foreach (var passive in passives)
            {
                foreach (var effect in passive.Effects)
                {
                    if (effect.Kind == EffectKind.Smelt)
                    {
                        side.SmeltStack += (int)effect.Value;
                    }
                }
            }

            if (Round > 1)
            {
                var hasteTarget = _utility.ApplyHaste(passives, side.Tracker);
                if (hasteTarget != null)
                {
                    Log(EffectLogKind.HasteReduced, side == Player, hasteTarget);
                }

                _utility.ApplyScheme(passives, side.Inventory.Equipped, side.Tracker);
            }

            int dotDamage = side.State.TickDots();
            if (dotDamage > 0)
            {
                Log(EffectLogKind.DotDamage, side == Player, null, BattleWinner.Draw, dotDamage);
            }

            side.ExtraRerolls = _drawModifiers.GetExtraRerolls(passives);
        }

        private void CheckUndying(EffectSideContext side)
        {
            if (_defense.TryUndying(side.State, side.GetActivePassives()))
            {
                Log(EffectLogKind.UndyingTriggered, side == Player);
            }
        }

        private void Log(EffectLogKind kind, bool isPlayer, EffectCardData card = null,
            BattleWinner winner = BattleWinner.Draw, int value1 = 0, int value2 = 0, int value3 = 0)
        {
            Logged?.Invoke(new EffectLogEntry(kind, Round, isPlayer, card, winner, value1, value2, value3));
        }

        private EffectScoreCalculator.Result Calculate(EffectSideContext side, EffectSideContext opponent, PokerHandResult hand)
        {
            return _calculator.Calculate(new EffectScoreCalculator.Input(hand.Score, hand.HandRank, side.UsedThisRound,
                side.GetActivePassives(), side.State.Hp, side.State.MaxHp, side.SmeltStack, side.CounterBonus,
                opponent.State.Shield, opponent.UtilityUses));
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }

        private static bool RollCrit(float chancePercent)
        {
            return chancePercent > 0f && Random.Range(0f, 100f) < chancePercent;
        }
    }
}
