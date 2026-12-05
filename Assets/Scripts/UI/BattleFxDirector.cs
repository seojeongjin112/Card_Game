using System;
using System.Collections.Generic;
using Core;
using Effect_Card;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 전투에서 일어나는 사건(라운드 시작, 정산, 피해, 회복, 실드)을 받아 연출 도구를 순서대로 호출한다. 연출은 로직에 영향을 주지 않는다.
    public class BattleFxDirector : MonoBehaviour
    {
        [Serializable]
        private class HandFx
        {
            [SerializeField] private HandRank _handRank;
            [SerializeField] private string _englishName;
            [SerializeField] private Color _color = Color.white;

            // 0이면 배너를 띄우지 않는다. 높을수록 색종이가 많아지고 4는 무지개 띠다.
            [SerializeField] private int _tier;

            public HandRank HandRank => _handRank;
            public string EnglishName => _englishName;
            public Color Color => _color;
            public int Tier => _tier;

            public HandFx(HandRank handRank, string englishName, Color color, int tier)
            {
                _handRank = handRank;
                _englishName = englishName;
                _color = color;
                _tier = tier;
            }
        }

        private readonly struct TimedAction
        {
            public float Time { get; }
            public Action Action { get; }

            public TimedAction(float time, Action action)
            {
                Time = time;
                Action = action;
            }
        }

        private sealed class SideWatcher
        {
            private readonly BattleFxDirector _owner;
            private readonly CombatantState _state;
            private readonly bool _isPlayer;

            public SideWatcher(BattleFxDirector owner, CombatantState state, bool isPlayer)
            {
                _owner = owner;
                _state = state;
                _isPlayer = isPlayer;
            }

            public void Subscribe()
            {
                Unsubscribe();
                _state.HpLost += OnHpLost;
                _state.HpHealed += OnHpHealed;
                _state.ShieldAdded += OnShieldAdded;
                _state.ShieldAbsorbed += OnShieldAbsorbed;
            }

            public void Unsubscribe()
            {
                _state.HpLost -= OnHpLost;
                _state.HpHealed -= OnHpHealed;
                _state.ShieldAdded -= OnShieldAdded;
                _state.ShieldAbsorbed -= OnShieldAbsorbed;
            }

            private void OnHpLost(int amount)
            {
                _owner.OnHpLost(_isPlayer, _state, amount);
            }

            private void OnHpHealed(int amount)
            {
                _owner.OnHpHealed(_isPlayer, amount);
            }

            private void OnShieldAdded(int amount)
            {
                _owner.PlayShield(_isPlayer, amount, _owner._shieldAddedFormat);
            }

            private void OnShieldAbsorbed(int amount)
            {
                _owner.PlayShield(_isPlayer, amount, _owner._shieldAbsorbedFormat);
            }
        }

        [SerializeField] private BattleController _controller;
        [SerializeField] private UiFxLayer _fx;
        [SerializeField] private UiFxSpawner _spawner;
        [SerializeField] private RectTransform _playerHud;
        [SerializeField] private RectTransform _enemyHud;
        [SerializeField] private RectTransform _playerBar;
        [SerializeField] private RectTransform _enemyBar;
        [SerializeField] private BattleHudSkin _hudSkin = new BattleHudSkin();

        [Header("등급별 발동 크기 (일반 < 희귀 < 영웅)")]
        [SerializeField] private float _commonScale = 0.45f;
        [SerializeField] private float _rareScale = 0.75f;
        [SerializeField] private float _epicScale = 1.15f;
        [SerializeField] private Color _rarePillarColor = new Color(0.35f, 0.65f, 1f, 0.9f);
        [SerializeField] private Vector2 _rarePillarSize = new Vector2(180f, 560f);
        [SerializeField] private Vector2 _epicPillarSize = new Vector2(360f, 900f);
        [SerializeField] private float _pillarLift = 160f;
        [SerializeField] private float _rarePillarLife = 0.55f;
        [SerializeField] private float _epicPillarLife = 0.9f;
        [SerializeField] private float _epicActivationShake = 1f;
        [SerializeField] private float _epicStarSize = 420f;
        [SerializeField] private int _epicWaveCount = 2;
        [SerializeField] private float _epicWaveGap = 0.14f;

        [Header("회전 카드 (영웅은 컷인 옆에서 두 바퀴, 희귀는 가운데에서 한 바퀴)")]
        [SerializeField] private Vector2 _epicSpinPosition = new Vector2(600f, 0f);
        [SerializeField] private float _epicSpinScale = 1.6f;
        [SerializeField] private float _epicSpinTurns = 2f;
        [SerializeField] private Vector2 _rareSpinPosition = new Vector2(0f, 80f);
        [SerializeField] private float _rareSpinScale = 1.2f;
        [SerializeField] private float _rareSpinTurns = 1f;
        [SerializeField] private float _rareSpinSeconds = 0.8f;

        [Header("전설 각성 연출이 터지는 순간")]
        [SerializeField] private float _awakenFlashOpacity = 0.85f;
        [SerializeField] private float _awakenFlashDuration = 0.35f;
        [SerializeField] private float _awakenShake = 2f;
        [SerializeField] private float _awakenStarSize = 900f;

        [Header("HP 패널 글자")]
        [SerializeField] private string _playerPanelTitle = "Y O U";
        [SerializeField] private string _enemyPanelTitle = "R I V A L";
        [SerializeField] private string _playerPanelName = "나";
        [SerializeField] private string _playerPanelSubtitle = "내 진영";
        [SerializeField] private string _enemyPanelSubtitleFormat = "난이도 · {0}";
        [SerializeField] private RectTransform _eventBox;

        [Header("라운드 배너")]
        [SerializeField] private string _roundFormat = "ROUND {0}";
        [SerializeField] private string _firstRoundSub = "나 VS AI";
        [SerializeField] private string _nextRoundSub = "다음 라운드";
        [SerializeField] private Color _firstRoundColor = new Color(1f, 0.35f, 0.24f, 1f);
        [SerializeField] private Color _nextRoundColor = new Color(0.9f, 0.64f, 0.24f, 1f);

        [Header("색")]
        [SerializeField] private Color _playerHitColor = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] private Color _enemyHitColor = new Color(1f, 0.88f, 0.54f, 1f);
        [SerializeField] private Color _healColor = new Color(0.44f, 1f, 0.66f, 1f);
        [SerializeField] private Color _shieldColor = new Color(0.61f, 0.76f, 1f, 1f);
        [SerializeField] private Color _playerChunkColor = new Color(0.24f, 1f, 0.58f, 1f);
        [SerializeField] private Color _enemyChunkColor = new Color(1f, 0.48f, 0.36f, 1f);
        [SerializeField] private Color _playerFlashColor = new Color(1f, 0.16f, 0.16f, 1f);
        [SerializeField] private Color _enemyFlashColor = Color.white;
        [SerializeField] private Color[] _hitBurstColors = { Color.white, new Color(1f, 0.88f, 0.54f, 1f), new Color(1f, 0.35f, 0.24f, 1f) };

        [Header("피해 연출 세기 (프로토타입 값)")]
        [SerializeField] private string _damageFormat = "-{0}";
        [SerializeField] private string _healFormat = "+{0} HP";

        [Header("데미지·회복 숫자 그림 (RuneUI 숫자·문자세트, 없으면 위 글자 형식으로 대신)")]
        [SerializeField] private string _damageDigitSet = "데미지_일반";
        // 에셋의 "데미지_큰피해" 세트는 글자색이 투명으로 빠진 채 내보내져 외곽선만 남았다. 일반 세트를 키워서 쓴다.
        [SerializeField] private float _heavyDamageDigitScale = 1.6f;
        [SerializeField] private string _healDigitSet = "회복_숫자";
        [SerializeField] private string _damageDigitFormat = "-{0}";
        [SerializeField] private string _healDigitFormat = "+{0}HP";
        [SerializeField] private string _shieldAddedFormat = "실드 +{0}";
        [SerializeField] private string _shieldAbsorbedFormat = "실드 -{0}";
        [SerializeField] private float _heavyHitRatio = 0.12f;
        [SerializeField] private Vector2 _shakePowerRange = new Vector2(0.6f, 2.6f);
        [SerializeField] private float _shakePowerBase = 0.6f;
        [SerializeField] private float _shakePowerPerRatio = 5f;
        [SerializeField] private float _lightFlashOpacity = 0.3f;
        [SerializeField] private float _heavyFlashOpacity = 0.5f;
        [SerializeField] private float _lightFlashDuration = 0.2f;
        [SerializeField] private float _heavyFlashDuration = 0.32f;
        [SerializeField] private float _ringBaseSize = 480f;
        [SerializeField] private float _ringSizePerRatio = 800f;
        [SerializeField] private float _ringDuration = 0.52f;
        [SerializeField] private int _burstBaseCount = 20;
        [SerializeField] private int _burstCountPerRatio = 120;
        [SerializeField] private int _burstMaxCount = 140;
        [SerializeField] private float _burstBaseSpeed = 200f;
        [SerializeField] private float _burstSpeedPerRatio = 500f;
        [SerializeField] private float _punchBase = 0.015f;
        [SerializeField] private float _punchPerRatio = 0.1f;
        [SerializeField] private float _punchMax = 0.06f;
        [SerializeField] private int _damageFontSize = 52;
        [SerializeField] private int _heavyDamageFontSize = 76;
        [SerializeField] private int _supportFontSize = 40;

        [Header("정산 연출 순서와 시간")]
        [SerializeField] private float _bannerGap = 1.15f;
        [SerializeField] private float _collisionDelay = 0.25f;
        [SerializeField] private float _streamDuration = 0.4f;
        [SerializeField] private int _streamCount = 30;
        [SerializeField] private int _tierConfettiThreshold = 3;
        [SerializeField] private int _tierConfettiCount = 60;
        [SerializeField] private int _topTierConfettiCount = 160;
        [SerializeField] private int _topTierSecondConfettiCount = 100;
        [SerializeField] private float _topTierSecondConfettiDelay = 0.7f;
        [SerializeField] private string _handBannerSubFormat = "{0} · 기본 {1}점";
        [SerializeField] private string _critText = "CRITICAL!";
        [SerializeField] private string _critSubFormat = "{0} 점수 → {1}";
        [SerializeField] private Color _critColor = new Color(1f, 0.35f, 0.24f, 1f);
        [SerializeField] private Color _critFlashColor = new Color(1f, 0.88f, 0.54f, 1f);
        [SerializeField] private string _playerLabel = "나";
        [SerializeField] private string _enemyLabel = "상대";
        [SerializeField] private string _drawText = "DRAW";
        [SerializeField] private string _drawSub = "점수가 같아 피해 없음";
        [SerializeField] private Color _drawColor = new Color(0.55f, 0.6f, 0.6f, 1f);
        [SerializeField] private string _recycledPopupText = "순환 발동! 재사용 가능";
        [SerializeField] private string _immunePopupText = "무적! 피해 무시";
        [SerializeField] private string _reducedPopupFormat = "급소 회피 -{0}%";
        [SerializeField] private string _shieldBrokenPopupText = "실드 파괴!";
        [SerializeField] private string _shieldPiercedPopupText = "실드 무시!";
        [SerializeField] private string _refitPopupFormat = "재정비 · {0} 쿨타임 -1";
        [SerializeField] private Color _cooldownPopupColor = new Color(1f, 0.878f, 0.541f, 1f);
        [SerializeField] private string _kickerText = "KICKER!";
        [SerializeField] private string _kickerSubFormat = "점수 동점 · {0} → 고정 피해 {1}";
        [SerializeField] private Color _kickerColor = new Color(0.33f, 0.6f, 1f, 1f);
        [SerializeField] private string _maxDamageText = "MAX DAMAGE";
        [SerializeField] private string _maxDamageSubFormat = "점수 차 {0} → 피해는 최대 {1}까지 (최대 HP의 {2}%)";
        [SerializeField] private Color _maxDamageColor = new Color(1f, 0.82f, 0.3f, 1f);
        [SerializeField] private Color _playerStreamColor = new Color(0.55f, 0.72f, 1f, 1f);
        [SerializeField] private Color _enemyStreamColor = new Color(1f, 0.6f, 0.52f, 1f);
        [SerializeField] private float _collisionRingSize = 760f;
        [SerializeField] private float _collisionRingDuration = 0.5f;
        [SerializeField] private int _collisionBurstCount = 36;
        [SerializeField] private float _collisionBurstSpeed = 360f;
        [SerializeField] private float _collisionShakePower = 0.7f;
        [SerializeField] private float _collisionFlashOpacity = 0.55f;
        [SerializeField] private float _collisionFlashDuration = 0.2f;
        [SerializeField] private float _critShakePower = 0.8f;
        [SerializeField] private float _critFlashOpacity = 0.5f;
        [SerializeField] private float _critFlashDuration = 0.25f;
        [SerializeField] private float _bigHitRatio = 0.2f;
        [SerializeField] private float _devastatingRatio = 0.35f;
        [SerializeField] private float _bigHitBannerDelay = 0.45f;
        [SerializeField] private string _bigHitText = "BIG HIT!";
        [SerializeField] private string _devastatingText = "DEVASTATING!";
        [SerializeField] private string _damageSubFormat = "{0} 피해";
        [SerializeField] private Color _bigHitColor = new Color(1f, 0.35f, 0.24f, 1f);

        [Header("효과 카드 연출")]
        [SerializeField] private UiFxCutIn _cutIn;
        [SerializeField] private EffectHandView _handView;
        [SerializeField] private EnemyEffectView _enemyView;
        [SerializeField] private Color _attackColor = new Color(1f, 0.35f, 0.24f, 1f);
        [SerializeField] private Color _disruptColor = new Color(0.49f, 0.3f, 0.77f, 1f);
        [SerializeField] private Color _supportColor = new Color(0.16f, 0.42f, 0.74f, 1f);
        [SerializeField] private Color _wildColor = new Color(0.9f, 0.64f, 0.24f, 1f);
        [SerializeField] private Color _otherColor = new Color(0.18f, 0.64f, 0.42f, 1f);
        [SerializeField] private Color _epicColor = new Color(0.49f, 0.3f, 0.77f, 1f);
        [SerializeField] private Color _legendColor = new Color(0.9f, 0.64f, 0.24f, 1f);
        [SerializeField] private Color _rivalColor = new Color(1f, 0.35f, 0.24f, 1f);
        [SerializeField] private string _epicSkillText = "◆ EPIC SKILL";
        [SerializeField] private string _legendSkillText = "★ LEGENDARY SKILL";
        [SerializeField] private string _rivalEpicText = "◆ RIVAL EPIC";
        [SerializeField] private string _rivalLegendText = "★ RIVAL LEGENDARY";
        [SerializeField] private float _epicCutInDuration = 1.25f;
        [SerializeField] private float _legendCutInDuration = 1.7f;
        [SerializeField] private float _shortCutInDuration = 0.7f;
        [SerializeField] private float _cutInFlashAt = 0.16f;
        [SerializeField] private float _cutInRingAt = 0.2f;
        [SerializeField] private float _activationAt = 0.88f;
        [SerializeField] private float _epicCutInShake = 0.8f;
        [SerializeField] private float _legendCutInShake = 1.3f;
        [SerializeField] private float _epicCutInFlashOpacity = 0.4f;
        [SerializeField] private float _legendCutInFlashOpacity = 0.6f;
        [SerializeField] private float _cutInFlashDuration = 0.3f;
        [SerializeField] private float _cutInRingSize = 900f;
        [SerializeField] private float _cutInRingDuration = 0.7f;
        [SerializeField] private int _cutInBurstCount = 50;
        [SerializeField] private float _cutInBurstSpeed = 420f;
        [SerializeField] private string _activatedText = "효과 발동!";
        [SerializeField] private string _enemyActivatedFormat = "{0}!";
        [SerializeField] private float _activationFlashOpacity = 0.28f;
        [SerializeField] private float _activationFlashDuration = 0.26f;
        [SerializeField] private float _activationRingSize = 420f;
        [SerializeField] private float _activationRingDuration = 0.65f;
        [SerializeField] private float _activationInnerRingSize = 260f;
        [SerializeField] private float _activationInnerRingDuration = 0.5f;
        [SerializeField] private float _activationPunch = 1.02f;
        [SerializeField] private int _activationBurstCount = 34;
        [SerializeField] private float _activationBurstSpeed = 200f;
        [SerializeField] private int _activationFontSize = 56;
        [SerializeField] private int _slotPopupFontSize = 36;

        // 프로토타입: 상대가 쓴 카드는 가운데 연출 없이 그 카드 자리에서만 링·파편·이름 팝업이 터진다(.pop.opfx 연보라 글자).
        [SerializeField] private Color _enemyActivatedColor = new Color(0.851f, 0.722f, 1f, 1f);
        [SerializeField] private float _enemySlotRingSize = 200f;
        [SerializeField] private float _enemySlotRingDuration = 0.5f;
        [SerializeField] private int _enemySlotBurstCount = 16;
        [SerializeField] private float _enemySlotBurstSpeed = 90f;
        [SerializeField] private Color _activationSparkColor = new Color(1f, 0.878f, 0.541f, 1f);
        [SerializeField] private string _epicGetText = "EPIC!";
        [SerializeField] private string _legendGetText = "LEGENDARY!";
        [SerializeField] private string _getSubFormat = "{0} 획득";
        [SerializeField] private float _getFlashOpacity = 0.7f;
        [SerializeField] private float _getFlashDuration = 0.45f;
        [SerializeField] private float _epicGetShake = 0.7f;
        [SerializeField] private float _legendGetShake = 1.2f;
        [SerializeField] private float _getRingSize = 1000f;
        [SerializeField] private float _getRingDuration = 0.9f;
        [SerializeField] private float _getInnerRingSize = 700f;
        [SerializeField] private float _getInnerRingDuration = 0.7f;
        [SerializeField] private float _getInnerRingDelay = 0.15f;
        [SerializeField] private int _epicGetBurstCount = 50;
        [SerializeField] private int _legendGetBurstCount = 90;
        [SerializeField] private float _getBurstSpeed = 460f;
        [SerializeField] private int _legendGetConfettiCount = 200;
        [SerializeField] private int _legendGetSecondConfettiCount = 100;
        [SerializeField] private float _legendGetSecondConfettiDelay = 0.7f;

        [Header("획득 화면 (프로토타입의 가운데 카드)")]
        [SerializeField] private UiFxGetCard _getCard;

        [Header("HP 위기 비네트 (프로토타입 danger / clutchPulse)")]
        [SerializeField] private float _dangerHpRatio = 0.3f;
        [SerializeField] private Color _dangerColor = new Color(1f, 0.12f, 0.12f, 1f);
        [SerializeField] private float _dangerStartAlpha = 0.6f;
        [SerializeField] private float _dangerMidAlpha = 0.25f;
        [SerializeField] private float _dangerPeriod = 1.1f;
        [SerializeField] private Vector2 _dangerFalloff = new Vector2(0.1f, 0.175f);
        [SerializeField] private float _clutchEnterRatio = 0.35f;
        [SerializeField] private float _clutchExitRatio = 0.45f;

        [Header("전투 배경음악 분위기 (프로토타입 battleMood: 우세·열세는 30%p 차이에서 들어가고 20%p 아래로 내려오면 나온다)")]
        [SerializeField] private float _musicLeadEnterGap = 0.3f;
        [SerializeField] private float _musicLeadExitGap = 0.2f;

        private MusicId _musicMood = MusicId.None;

        // 점수 카운트업 동안 이 간격마다 째깍 소리를 낸다.
        [SerializeField] private float _scoreTickInterval = 0.07f;
        [SerializeField] private Color _clutchColor = new Color(0.745f, 0.157f, 1f, 1f);
        [SerializeField] private float _clutchStartAlpha = 0.4f;
        [SerializeField] private float _clutchMidAlpha = 0.55f;
        [SerializeField] private float _clutchPeriod = 0.9f;
        [SerializeField] private Vector2 _clutchFalloff = new Vector2(0.12f, 0.21f);
        [SerializeField] private float _vignetteFadeSeconds = 0.4f;

        [Header("장착 연출 (프로토타입 equip)")]
        [SerializeField] private float _equipBurstDelay = 0.45f;
        [SerializeField] private Color _equipColor = new Color(1f, 0.88f, 0.54f, 1f);
        [SerializeField] private Color[] _equipBurstColors = { new Color(1f, 0.88f, 0.54f, 1f), Color.white };
        [SerializeField] private float _equipRingSize = 240f;
        [SerializeField] private float _equipRingDuration = 0.5f;
        [SerializeField] private int _equipBurstCount = 20;
        [SerializeField] private float _equipBurstSpeed = 120f;

        [Header("별·방울·반짝임 크기")]
        [SerializeField] private float _hitStarBase = 240f;
        [SerializeField] private float _hitStarPerRatio = 400f;
        [SerializeField] private float _hitInnerRingBase = 200f;
        [SerializeField] private float _hitInnerRingPerRatio = 300f;
        [SerializeField] private float _hitInnerRingDuration = 0.38f;
        [SerializeField] private float _collisionStarSize = 260f;
        [SerializeField] private float _critStarSize = 220f;
        [SerializeField] private float _legendRevealStarSize = 320f;
        [SerializeField] private Color _healSparkleColor = new Color(0.44f, 1f, 0.66f, 1f);
        [SerializeField] private int _healSparkleCount = 22;

        [Header("상대 이름표 (시작 화면에서 고른 난이도)")]
        [SerializeField] private string _rivalPrefix = "AI";
        [SerializeField] private string _rivalFormat = "AI · {0}";
        [SerializeField] private string[] _difficultyNames = { "쉬움", "보통", "어려움" };

        [Header("결과 화면 (프로토타입 endov)")]
        [SerializeField] private BattleResultView _resultView;
        [SerializeField] private string _endWinFormat = "승리 · {0}라운드";
        [SerializeField] private string _endLoseFormat = "패배 · {0}라운드";
        [SerializeField] private string _endHpFormat = "나 HP {0} · 상대 HP {1}";
        [SerializeField] private string _endRestartLabel = "새 게임";
        [SerializeField] private string _endLobbyLabel = "로비로 가기";
        [SerializeField] private string _endLobbyTabId = "home";
        [SerializeField] private float _endLobbyFadeSeconds = 0.35f;

        [Header("쇼다운 점수판 (프로토타입 sd)")]
        [SerializeField] private float _boardHeight = 236f;
        [SerializeField] private float _scoreCountSeconds = 0.8f;

        [Header("상대 패 공개 (프로토타입 sd-c open)")]
        [SerializeField] private EnemyHandView _enemyHandView;
        [SerializeField] private float _afterRevealPause = 0.2f;
        [SerializeField] private Color[] _flipBurstColors = { Color.white, new Color(1f, 0.88f, 0.54f, 1f) };
        [SerializeField] private int _flipBurstCount = 5;
        [SerializeField] private float _flipBurstSpeed = 40f;

        [Header("낸 카드 튀기 (프로토타입 족보 배너 때)")]
        [SerializeField] private PokerHandView _pokerHand;

        [Header("점수 카운트업 연결")]
        [SerializeField] private EffectSettleSummaryView _settleSummary;

        [Header("패시브 발동 연출")]
        [SerializeField] private float _passiveStep = 0.38f;
        [SerializeField] private float _passiveTail = 0.5f;
        [SerializeField] private string _passiveFormat = "효과 발동! {0}";
        [SerializeField] private string _epicPassiveText = "◆ EPIC";
        [SerializeField] private string _legendPassiveText = "★ LEGENDARY";
        [SerializeField] private float _passiveRingSize = 160f;
        [SerializeField] private float _passiveRingDuration = 0.45f;
        [SerializeField] private float _passiveHighRingSize = 300f;
        [SerializeField] private float _passiveHighRingDuration = 0.6f;
        [SerializeField] private int _passiveBurstCount = 10;
        [SerializeField] private float _passiveBurstSpeed = 70f;
        [SerializeField] private int _passiveHighBurstCount = 26;
        [SerializeField] private float _passiveHighBurstSpeed = 150f;
        [SerializeField] private float _passiveHighFlashOpacity = 0.3f;
        [SerializeField] private float _passiveHighFlashDuration = 0.26f;
        [SerializeField] private float _passivePopupLift = 60f;
        [SerializeField] private float _passiveRarityLift = 120f;

        [Header("히트스톱 (초)")]
        [SerializeField] private float _lightHitStop = 0.045f;
        [SerializeField] private float _heavyHitStop = 0.1f;
        [SerializeField] private float _critHitStop = 0.12f;

        [Header("배경 문양")]
        [SerializeField] private UiFxBackground _background;
        [SerializeField] private float _roundPulse = 0.6f;
        [SerializeField] private float _hitPulse = 0.5f;
        [SerializeField] private float _activationPulse = 0.8f;

        [Header("전투 종료 연출")]
        [SerializeField] private float _endDelay = 0.6f;
        [SerializeField] private string _victoryText = "VICTORY";
        [SerializeField] private string _victorySub = "승리!";
        [SerializeField] private string _defeatText = "DEFEAT";
        [SerializeField] private string _defeatSub = "패배...";
        [SerializeField] private string _endDrawText = "DRAW";
        [SerializeField] private string _endDrawSub = "무승부";
        [SerializeField] private Color _victoryColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color _defeatColor = new Color(1f, 0.2f, 0.2f, 1f);
        [Header("승리 (프로토타입 값)")]
        [SerializeField] private Color _winFlashColor = new Color(1f, 0.88f, 0.54f, 1f);
        [SerializeField] private float _winFlashOpacity = 0.6f;
        [SerializeField] private float _winFlashDuration = 0.5f;
        [SerializeField] private float _winBurstDelay = 0.45f;
        [SerializeField] private float _winRingSize = 900f;
        [SerializeField] private float _winRingDuration = 0.9f;
        [SerializeField] private int _winBurstCount = 80;
        [SerializeField] private float _winBurstSpeed = 420f;
        [SerializeField] private Color[] _winBurstColors =
        {
            new Color(1f, 0.88f, 0.54f, 1f), Color.white, new Color(0.16f, 0.42f, 0.74f, 1f), new Color(1f, 0.35f, 0.24f, 1f)
        };
        [SerializeField] private int _winConfettiCount = 220;
        [SerializeField] private int _winSecondConfettiCount = 120;
        [SerializeField] private float _winSecondConfettiDelay = 1.5f;

        [Header("패배 (프로토타입 값)")]
        [SerializeField] private Color _loseFlashColor = new Color(1f, 0.16f, 0.16f, 1f);
        [SerializeField] private float _loseFlashOpacity = 0.5f;
        [SerializeField] private float _loseFlashDuration = 0.6f;
        [SerializeField] private float _loseShake = 1.6f;
        [SerializeField] private float _loseCrackDelay = 0.2f;
        [SerializeField] private int _loseCrackLines = 9;
        [SerializeField] private int _loseCrackSegments = 6;
        [SerializeField] private float _loseCrackDrawSeconds = 0.6f;
        [SerializeField] private float _loseCrackLife = 6.8f;
        [SerializeField] private Color _loseWashColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private float _loseWashOpacity = 0.5f;
        [SerializeField] private float _loseWashDelay = 0.7f;
        [SerializeField] private float _loseWashDuration = 6f;

        [Header("드래프트 카드 공개 연출")]
        [SerializeField] private EffectDraftView _draftView;
        [SerializeField] private Color _legendRevealFlashColor = new Color(1f, 0.96f, 0.78f, 1f);
        [SerializeField] private Color _epicRevealFlashColor = new Color(0.91f, 0.82f, 1f, 1f);
        [SerializeField] private float _legendRevealFlashOpacity = 0.55f;
        [SerializeField] private float _epicRevealFlashOpacity = 0.35f;
        [SerializeField] private float _legendRevealFlashDuration = 0.35f;
        [SerializeField] private float _epicRevealFlashDuration = 0.28f;
        [SerializeField] private float _legendRevealRingSize = 440f;
        [SerializeField] private float _epicRevealRingSize = 330f;
        [SerializeField] private float _legendRevealRingDuration = 0.65f;
        [SerializeField] private float _epicRevealRingDuration = 0.55f;
        [SerializeField] private int _legendRevealBurstCount = 44;
        [SerializeField] private int _epicRevealBurstCount = 28;
        [SerializeField] private float _legendRevealBurstSpeed = 230f;
        [SerializeField] private float _epicRevealBurstSpeed = 170f;
        [SerializeField] private float _legendRevealShake = 0.8f;

        [SerializeField]
        private List<HandFx> _handFx = new List<HandFx>
        {
            new HandFx(HandRank.HighCard, "HIGH CARD", new Color(0.62f, 0.8f, 0.72f, 1f), 0),
            new HandFx(HandRank.OnePair, "ONE PAIR", new Color(0.62f, 0.8f, 0.72f, 1f), 0),
            new HandFx(HandRank.TwoPair, "TWO PAIR", new Color(0.16f, 0.42f, 0.74f, 1f), 1),
            new HandFx(HandRank.ThreeOfAKind, "THREE OF A KIND", new Color(0.18f, 0.64f, 0.42f, 1f), 1),
            new HandFx(HandRank.Straight, "STRAIGHT", new Color(0.9f, 0.64f, 0.24f, 1f), 2),
            new HandFx(HandRank.Flush, "FLUSH", new Color(0.9f, 0.64f, 0.24f, 1f), 2),
            new HandFx(HandRank.FullHouse, "FULL HOUSE", new Color(0.49f, 0.3f, 0.77f, 1f), 2),
            new HandFx(HandRank.FourOfAKind, "FOUR OF A KIND", new Color(1f, 0.35f, 0.24f, 1f), 3),
            new HandFx(HandRank.StraightFlush, "STRAIGHT FLUSH", new Color(1f, 0.35f, 0.24f, 1f), 3),
            new HandFx(HandRank.RoyalStraightFlush, "ROYAL FLUSH", Color.white, 4)
        };

        private readonly List<TimedAction> _timeline = new List<TimedAction>();
        private readonly List<Action> _due = new List<Action>();

        // 같은 카드의 컷인은 한 판에서 두 번째부터 짧게 보여 준다(프로토타입 규칙). 새 전투가 시작되면 비운다.
        private readonly HashSet<(bool, EffectCardData)> _cutInSeen = new HashSet<(bool, EffectCardData)>();

        // 컷인이 겹쳐 덮어써지지 않도록, 앞 컷인이 끝나기까지 남은 시간을 센다.
        private float _cutInBusyFor;
        private UiFxCardFly _cardFly;
        private int _playerUseOrder;
        private int _enemyUseOrder;
        private SideWatcher _playerWatcher;
        private SideWatcher _enemyWatcher;
        private EffectBattleCoordinator _coordinator;
        private float _clock;

        // 정산 중 일어나는 피해 연출을 이 시간만큼 미룬다. 점수 연출이 끝난 뒤에 맞는 모습이 나오게 하려는 것이다.
        private float _hitDelay;
        private float _settleDelay;
        private bool _started;
        private UiEndOverlay _endOverlay;
        private UiShowdownBoard _showdown;
        private UiHandCutIn _handCutIn;
        private UiFxLegendAwaken _awaken;
        private UiFxSpinCard _spin;
        private UiHudPanel _playerPanel;
        private UiHudPanel _enemyPanel;
        private UiFxHudHit _playerHudHit;
        private UiFxHudHit _enemyHudHit;
        private UiFxVignette _dangerVignette;
        private UiFxVignette _clutchVignette;
        private bool _clutchOn;
        private bool _passiveFlashed;
        private float _hitStopRemaining;
        private float _savedTimeScale = 1f;

        // 상태 객체가 BattleController.Awake에서 만들어지므로, 모든 Awake가 끝난 Start에서 연결한다.
        private void Start()
        {
            var state = _controller.State;
            _playerWatcher = new SideWatcher(this, state.Player, true);
            _enemyWatcher = new SideWatcher(this, state.Enemy, false);
            _coordinator = _controller.Coordinator;
            BuildHudReactions();
            ShowRivalDifficulty();
            _started = true;
            RefreshMood();
            if (_settleSummary != null)
            {
                _settleSummary.SetDirected(true);
            }

            Subscribe();

            // 컨트롤러가 먼저 Start해 첫 라운드 알림이 이미 지나갔다면 지금 라운드를 직접 보여 준다.
            if (_controller.Round > 0)
            {
                PlayRoundBanner(_controller.Round);
            }
        }

        private void OnEnable()
        {
            if (_started)
            {
                Subscribe();
                if (_settleSummary != null)
                {
                    _settleSummary.SetDirected(true);
                }
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
            EndHitStop();
            HoldHpBars(false);
            if (_started)
            {
                _playerHudHit.Cancel();
                _enemyHudHit.Cancel();
            }

            if (_settleSummary != null)
            {
                _settleSummary.SetDirected(false);
            }
        }

        private void Update()
        {
            if (_hitStopRemaining > 0f)
            {
                // timeScale이 0이면 deltaTime이 멈추므로 풀리는 시간은 실제 시간으로 센다.
                _hitStopRemaining -= Time.unscaledDeltaTime;
                if (_hitStopRemaining <= 0f)
                {
                    EndHitStop();
                }
            }

            Tick(Time.deltaTime);
        }

        // 프로토타입의 freeze: 강한 타격 순간에 화면 연출을 아주 잠깐 멈춰 묵직함을 준다.
        private void StartHitStop(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            if (_hitStopRemaining <= 0f)
            {
                _savedTimeScale = Time.timeScale;
            }

            _hitStopRemaining = Mathf.Max(_hitStopRemaining, seconds);
            Time.timeScale = 0f;
        }

        private void EndHitStop()
        {
            if (_hitStopRemaining > 0f || Time.timeScale == 0f)
            {
                Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
            }

            _hitStopRemaining = 0f;
        }

        // 시작 화면에서 고른 난이도가 상대 이름표에 보이도록 "AI · 보통" 글자를 바꾼다.
        private void ShowRivalDifficulty()
        {
            int index = (int)_controller.Difficulty;
            if (index < 0 || index >= _difficultyNames.Length)
            {
                return;
            }

            if (_enemyPanel != null)
            {
                _enemyPanel.SetName(string.Format(_rivalFormat, _difficultyNames[index]));
                _enemyPanel.SetSubtitle(string.Format(_enemyPanelSubtitleFormat, _difficultyNames[index]));
            }

            foreach (var label in _enemyHud.GetComponentsInChildren<Text>(true))
            {
                if (label.text.StartsWith(_rivalPrefix))
                {
                    label.text = string.Format(_rivalFormat, _difficultyNames[index]);
                }
            }
        }

        // 기존 HUD 자리에 HP 패널을 그린다. 이름은 씬에 적힌 글자를 그대로 가져온다.
        private void BuildHudPanels()
        {
            var font = _playerBar.GetComponentInChildren<Text>(true).font;
            _playerPanel = UiHudPanel.Create(_playerHud, _playerBar, true, _playerPanelTitle,
                FindHudName(_playerHud, _playerPanelName), _playerPanelSubtitle, font);
            _enemyPanel = UiHudPanel.Create(_enemyHud, _enemyBar, false, _enemyPanelTitle,
                FindHudName(_enemyHud, _rivalPrefix), string.Empty, font);

            var playerBar = _playerBar.GetComponent<HpBarView>();
            if (playerBar != null)
            {
                playerBar.AttachPanel(_playerPanel);
            }

            var enemyBar = _enemyBar.GetComponent<HpBarView>();
            if (enemyBar != null)
            {
                enemyBar.AttachPanel(_enemyPanel);
            }

            // 첫 전투 시작 전에도 칸이 비어 보이지 않게 지금 값을 한 번 채운다.
            var state = _controller.State;
            _playerPanel.SetHp(state.Player.Hp, state.Player.MaxHp);
            _enemyPanel.SetHp(state.Enemy.Hp, state.Enemy.MaxHp);
            RefreshHudStatus();
        }

        private static string FindHudName(RectTransform hud, string prefix)
        {
            foreach (var label in hud.GetComponentsInChildren<Text>(true))
            {
                if (label.text.StartsWith(prefix))
                {
                    return label.text;
                }
            }

            return prefix;
        }

        // 지속 피해·실드 같은 상태는 사건마다 따로 알림이 없어서, 전투가 바뀌는 알림을 받을 때마다 다시 그린다.
        private void RefreshHudStatus()
        {
            if (_playerPanel == null)
            {
                return;
            }

            var state = _controller.State;
            _playerPanel.SetStatus(state.Player);
            _enemyPanel.SetStatus(state.Enemy);
        }

        // 씬에 오브젝트를 더하지 않고 기존 HUD에 흔들림을 걸고, 비네트 두 장은 효과 레이어 맨 아래에 코드로 만든다.
        private void BuildHudReactions()
        {
            // 피격 반응이 HUD 색을 기억하기 전에 그림을 먼저 입힌다.
            if (UiHudPanel.IsAvailable)
            {
                BuildHudPanels();
            }
            else
            {
                _hudSkin.Apply(_playerHud, _playerBar, true);
                _hudSkin.Apply(_enemyHud, _enemyBar, false);
            }

            var settings = new UiFxHudHit.Settings();
            _playerHudHit = new UiFxHudHit(_playerHud, _playerBar, settings);
            _enemyHudHit = new UiFxHudHit(_enemyHud, _enemyBar, settings);

            // 점수판은 이벤트 박스의 위쪽 칸을 덮는다. 같은 부모(Stage)의 맨 위에 두어 제목 글자 위에 그려지게 한다.
            var stage = (RectTransform)_eventBox.parent;
            var boxImage = _eventBox.GetComponent<Image>();
            Color boardColor = boxImage != null ? boxImage.color : new Color(0.05f, 0.15f, 0.12f, 1f);
            boardColor.a = 1f;
            Vector2 boardSize = new Vector2(_eventBox.rect.width, _boardHeight);
            Vector2 boardPosition = _eventBox.anchoredPosition + Vector2.up * (_eventBox.rect.height / 2f - _boardHeight / 2f);
            var font = _playerBar.GetComponentInChildren<Text>(true).font;
            _showdown = UiShowdownBoard.Create(stage, font, boardSize, boardPosition, boardColor);
            _showdown.transform.SetAsLastSibling();
            _showdown.CardOpened += OnBoardCardOpened;

            _awaken = UiFxLegendAwaken.Create((RectTransform)_fx.transform, font);
            _awaken.Impacted += OnAwakenImpact;
            _spin = UiFxSpinCard.Create((RectTransform)_fx.transform, font);
            _handCutIn = UiHandCutIn.Create((RectTransform)_fx.transform, font);

            var layer = (RectTransform)_fx.transform;
            _dangerVignette = UiFxVignette.Create(layer, "DangerVignette", _dangerFalloff);
            _clutchVignette = UiFxVignette.Create(layer, "ClutchVignette", _clutchFalloff);
            _clutchVignette.transform.SetAsFirstSibling();
            _dangerVignette.transform.SetAsFirstSibling();

            // 결과 화면은 비네트 바로 위, 플래시와 컷인 아래에 둔다. 승리 폭죽과 번쩍임이 그 위에 그려진다.
            _endOverlay = UiEndOverlay.Create(layer, font);
            _endOverlay.transform.SetSiblingIndex(2);
            if (_resultView != null)
            {
                _endOverlay.SetButtonAction(_resultView.TriggerNext, _endRestartLabel);
            }

            // 결과 화면에서 바로 홈으로 돌아갈 수 있게 한다. 화면 전체를 덮는 어두운 막이 지나간 뒤 씬이 바뀐다.
            var rootCanvas = layer.GetComponentInParent<Canvas>();
            var fadeRoot = rootCanvas != null ? (RectTransform)rootCanvas.rootCanvas.transform : layer;
            _endOverlay.SetLobbyAction(
                () => UiScreenFade.Create(fadeRoot, _endLobbyFadeSeconds).GoTo(UiLobbyChrome.GetSceneName(_endLobbyTabId)),
                _endLobbyLabel);
        }

        // 내 HP가 위험하면 붉게, 양쪽 모두 벼랑 끝이면 보라색으로 화면 가장자리가 숨 쉰다. 접전은 들어갈 때와 나올 때 기준을 달리한다.
        private void RefreshMood()
        {
            var state = _controller.State;
            float mine = state.Player.Hp / (float)state.Player.MaxHp;
            float theirs = state.Enemy.Hp / (float)state.Enemy.MaxHp;
            bool alive = state.Player.Hp > 0 && state.Enemy.Hp > 0;

            bool danger = alive && mine <= _dangerHpRatio;
            if (danger && !_dangerVignette.IsActive)
            {
                GameAudio.Play(SoundId.BattleHpDanger);
                _dangerVignette.Show(_dangerColor, _dangerStartAlpha, _dangerMidAlpha, _dangerPeriod, _vignetteFadeSeconds);
            }
            else if (!danger && _dangerVignette.IsActive)
            {
                _dangerVignette.Hide();
            }

            float limit = _clutchOn ? _clutchExitRatio : _clutchEnterRatio;
            _clutchOn = alive && mine <= limit && theirs <= limit;
            if (_clutchOn && !_clutchVignette.IsActive)
            {
                _clutchVignette.Show(_clutchColor, _clutchStartAlpha, _clutchMidAlpha, _clutchPeriod, _vignetteFadeSeconds);
            }
            else if (!_clutchOn && _clutchVignette.IsActive)
            {
                _clutchVignette.Hide();
            }

            UpdateBattleMusic(mine, theirs, alive);
        }

        // 접전(둘 다 HP 낮음)이 가장 먼저, 그다음 우세·열세, 아니면 평소 음악. 내 HP가 위험하면 차이와 상관없이 열세 음악이다.
        // 승패가 난 뒤에는 결과 음악을 덮어쓰지 않도록 바꾸지 않는다.
        private void UpdateBattleMusic(float mine, float theirs, bool alive)
        {
            if (!alive)
            {
                return;
            }

            float gap = mine - theirs;
            MusicId mood;
            if (_clutchOn)
            {
                mood = MusicId.BattleClose;
            }
            else if (gap >= (_musicMood == MusicId.BattleWinning ? _musicLeadExitGap : _musicLeadEnterGap))
            {
                mood = MusicId.BattleWinning;
            }
            else if (-gap >= (_musicMood == MusicId.BattleLosing ? _musicLeadExitGap : _musicLeadEnterGap) || mine <= _dangerHpRatio)
            {
                mood = MusicId.BattleLosing;
            }
            else
            {
                mood = MusicId.BattleNormal;
            }

            _musicMood = mood;
            GameAudio.PlayMusic(mood);
        }

        public void Tick(float dt)
        {
            if (_started)
            {
                _showdown.Tick(dt);
                _endOverlay.Tick(dt);
                _playerHudHit.Tick(dt);
                _enemyHudHit.Tick(dt);
                _dangerVignette.Tick(dt);
                _clutchVignette.Tick(dt);
            }

            _cutInBusyFor = Mathf.Max(0f, _cutInBusyFor - dt);
            if (_awaken != null)
            {
                _awaken.Tick(dt);
            }

            if (_spin != null)
            {
                _spin.Tick(dt);
            }

            if (_handCutIn != null)
            {
                _handCutIn.Tick(dt);
            }


            if (_timeline.Count == 0)
            {
                return;
            }

            _clock += dt;

            // 실행 중에 새 예약이 생길 수 있어서, 시간이 된 것을 먼저 모아 지우고 나서 실행한다.
            _due.Clear();
            for (int i = _timeline.Count - 1; i >= 0; i--)
            {
                if (_timeline[i].Time <= _clock)
                {
                    _due.Add(_timeline[i].Action);
                    _timeline.RemoveAt(i);
                }
            }

            for (int i = _due.Count - 1; i >= 0; i--)
            {
                _due[i]();
            }

            if (_timeline.Count == 0)
            {
                _clock = 0f;
            }
        }

        private void Subscribe()
        {
            _controller.RoundStarted -= OnRoundStarted;
            _controller.RoundStarted += OnRoundStarted;
            _controller.BattleEnded -= OnBattleEnded;
            _controller.BattleEnded += OnBattleEnded;
            _playerWatcher.Subscribe();
            _enemyWatcher.Subscribe();

            if (_coordinator != null)
            {
                _coordinator.ScoresResolved -= OnScoresResolved;
                _coordinator.ScoresResolved += OnScoresResolved;
                _coordinator.Settled -= OnSettled;
                _coordinator.Settled += OnSettled;
                _coordinator.Logged -= OnLogged;
                _coordinator.Logged += OnLogged;
                _coordinator.Changed -= RefreshHudStatus;
                _coordinator.Changed += RefreshHudStatus;
            }

            if (_draftView != null)
            {
                _draftView.CardRevealed -= OnCardRevealed;
                _draftView.CardRevealed += OnCardRevealed;
                _draftView.CardEquipped -= OnCardEquipped;
                _draftView.CardEquipped += OnCardEquipped;
            }
        }

        private void Unsubscribe()
        {
            if (!_started)
            {
                return;
            }

            _controller.RoundStarted -= OnRoundStarted;
            _controller.BattleEnded -= OnBattleEnded;
            _playerWatcher.Unsubscribe();
            _enemyWatcher.Unsubscribe();

            if (_coordinator != null)
            {
                _coordinator.ScoresResolved -= OnScoresResolved;
                _coordinator.Settled -= OnSettled;
                _coordinator.Logged -= OnLogged;
                _coordinator.Changed -= RefreshHudStatus;
            }

            if (_draftView != null)
            {
                _draftView.CardRevealed -= OnCardRevealed;
                _draftView.CardEquipped -= OnCardEquipped;
            }
        }

        // 점수판의 카드가 뒤집히기 시작하는 순간 작은 불꽃이 튄다.
        private void OnBoardCardOpened(RectTransform card)
        {
            GameAudio.Play(SoundId.CardFlip);
            _spawner.Burst(_spawner.ToLocal(card), _flipBurstColors, _flipBurstCount, _flipBurstSpeed);
        }

        private void Schedule(float delay, Action action)
        {
            if (delay <= 0f)
            {
                action();
                return;
            }

            _timeline.Add(new TimedAction(_clock + delay, action));
        }

        // 다음 라운드가 시작되면 앞 라운드의 남은 연출은 의미가 없으므로 버린다.
        private void OnRoundStarted(int round)
        {
            if (_awaken != null)
            {
                _awaken.Cancel();
            }

            if (_spin != null)
            {
                _spin.Cancel();
            }

            if (_handCutIn != null)
            {
                _handCutIn.Cancel();
            }

            RefreshHudStatus();
            _timeline.Clear();
            _clock = 0f;
            _hitDelay = 0f;
            _settleDelay = 0f;

            // 타격 전에 다음 판으로 넘어가 예약이 버려졌어도 HP는 실제 값을 보여야 한다.
            HoldHpBars(false);
            _cutInBusyFor = 0f;
            ClearSpotlight();
            if (_showdown != null)
            {
                _showdown.Hide();
            }

            _endOverlay.Hide();
            PlayRoundBanner(round);

            // 새 판이 시작되면 결과 음악에서 전투 음악으로 돌아온다(HP가 다시 가득 찬 상태로 분위기를 고른다).
            RefreshMood();
        }

        // 마지막 피해 연출이 끝난 뒤에 승패 연출이 나오도록 피해 지연 뒤로 미룬다.
        private void OnBattleEnded(BattleWinner winner, int round)
        {
            Schedule(Mathf.Max(_hitDelay, _settleDelay) + _endDelay, () => PlayBattleEnd(winner));
            _settleDelay = 0f;
        }

        private void PlayBattleEnd(BattleWinner winner)
        {
            _dangerVignette.Hide();
            _clutchVignette.Hide();
            _clutchOn = false;
            if (winner == BattleWinner.Player)
            {
                _fx.Flash(_winFlashColor, _winFlashOpacity, _winFlashDuration);
                Schedule(_winBurstDelay, () =>
                {
                    _spawner.Burst(Vector2.zero, _winBurstColors, _winBurstCount, _winBurstSpeed);
                    _spawner.Ring(Vector2.zero, _winFlashColor, _winRingSize, _winRingDuration);
                });
                _spawner.Confetti(_winConfettiCount);
                Schedule(_winSecondConfettiDelay, () => _spawner.Confetti(_winSecondConfettiCount));
                ShowEndOverlay(true);
            }
            else if (winner == BattleWinner.Enemy)
            {
                _fx.Flash(_loseFlashColor, _loseFlashOpacity, _loseFlashDuration);
                _fx.Shake(_loseShake);
                Schedule(_loseCrackDelay, () => _spawner.Crack(_loseCrackLines, _loseCrackSegments, _loseCrackDrawSeconds, _loseCrackLife));
                // 프로토타입은 화면 전체를 흑백으로 만든다. UI에는 그 필터가 없어서 회색 막으로 색이 빠진 느낌만 낸다.
                Schedule(_loseWashDelay, () => _fx.Flash(_loseWashColor, _loseWashOpacity, _loseWashDuration));
                ShowEndOverlay(false);
            }
            else
            {
                _fx.ShowBanner(_endDrawText, _endDrawSub, _drawColor, false);
            }
        }

        // 버튼으로 새 게임을 시작할 수 있을 때는 결과 화면을, 아니면 이전처럼 배너를 보여 준다.
        private void ShowEndOverlay(bool win)
        {
            if (_resultView == null)
            {
                _fx.ShowBanner(win ? _victoryText : _defeatText, win ? _victorySub : _defeatSub, win ? _victoryColor : _defeatColor, win);
                return;
            }

            var state = _controller.State;
            _endOverlay.Show(win, _controller.Round, state.Player.Hp, state.Enemy.Hp, _endWinFormat, _endLoseFormat, _endHpFormat);
            GameAudio.Play(win ? SoundId.ResultWin : SoundId.ResultLose);
            GameAudio.PlayMusic(win ? MusicId.ResultWin : MusicId.ResultLose);
            _musicMood = MusicId.None;
        }

        private void PlayRoundBanner(int round)
        {
            GameAudio.Play(SoundId.BattleRoundStart);
            Pulse(_roundPulse);
            bool first = round == 1;
            _fx.ShowBanner(string.Format(_roundFormat, round), first ? _firstRoundSub : _nextRoundSub,
                first ? _firstRoundColor : _nextRoundColor, false);
        }

        // 정산 연출: 족보 배너 → 치명타 → 충돌 → 광선(또는 무승부). 마지막에 피해 연출이 이어지도록 지연 시간을 정한다.
        private void OnScoresResolved(EffectBattleCoordinator.SettlePreview preview)
        {
            // 정산 직전에 상대 액티브 컷인이 돌고 있다면 그것이 끝난 뒤에 점수 연출을 시작한다.
            float time = _cutInBusyFor;

            // 이 알림 바로 뒤에 피해가 적용되므로, 여기서 HP 화면을 붙들어 둔다.
            HoldHpBars(true);

            // 점수판은 정산이 시작되는 순간 0점으로 먼저 떠 있고, 뒤에서 숫자가 올라간다.
            if (_showdown != null)
            {
                Schedule(time, () =>
                {
                    _showdown.Show(_playerLabel, _enemyLabel, _pokerHand != null ? _pokerHand.GetSelectedCards() : null,
                        _controller.EnemyBestCards, _enemyHandView != null ? _enemyHandView.BackSprite : null);
                });
                Schedule(time + _showdown.IntroSeconds, _showdown.OpenCards);
            }

            // 프로토타입 순서: 패를 하나씩 뒤집어 공개하고 잠깐 쉰 뒤에 족보 연출이 시작된다.
            if (_showdown != null)
            {
                time += _showdown.IntroSeconds + _showdown.RevealSeconds + _afterRevealPause;
            }

            var handFx = FindHandFx(preview.PlayerHand.HandRank);
            if (handFx != null && handFx.HandRank != HandRank.HighCard)
            {
                Schedule(time, () => PlayHandBanner(handFx, preview.PlayerHand));
                time += _handCutIn != null ? _handCutIn.Duration : _bannerGap;
            }

            time = SchedulePassiveFlash(time, true, preview.PlayerPassives);
            time = SchedulePassiveFlash(time, false, preview.EnemyPassives);
            if (_passiveFlashed)
            {
                time += _passiveTail;
                Schedule(time, ClearSpotlight);
                _passiveFlashed = false;
            }

            // 프로토타입 순서: 패시브 발동 뒤에 점수 숫자가 올라가고, 그 다음에 치명타가 터진다.
            if (_settleSummary != null)
            {
                Schedule(time, _settleSummary.BeginCount);
            }

            if (_showdown != null)
            {
                Schedule(time, () =>
                {
                    _showdown.ShowDetails(preview.PlayerHand.Name, preview.EnemyHand.Name);
                    _showdown.CountTo(preview.PlayerBaseScore, preview.EnemyBaseScore, _scoreCountSeconds);
                });

                int ticks = Mathf.Max(1, Mathf.CeilToInt(_scoreCountSeconds / Mathf.Max(0.01f, _scoreTickInterval)));
                for (int i = 0; i < ticks; i++)
                {
                    Schedule(time + i * _scoreTickInterval, () => GameAudio.Play(SoundId.UiScoreTick));
                }
            }

            time += _scoreCountSeconds;

            if (preview.PlayerCrit)
            {
                Schedule(time, () => PlayCrit(true, preview.PlayerScore));
                time += _bannerGap;
            }

            if (preview.EnemyCrit)
            {
                Schedule(time, () => PlayCrit(false, preview.EnemyScore));
                time += _bannerGap;
            }

            time += _collisionDelay;

            // 두 점수가 부딪히려고 달려드는 동안 기다렸다가, 닿는 순간 충돌 연출을 터뜨린다.
            if (_showdown != null)
            {
                bool hasWinner = preview.Winner != BattleWinner.Draw;
                bool playerWon = preview.Winner == BattleWinner.Player;
                Schedule(time, () =>
                {
                    GameAudio.Play(SoundId.BattleClash);
                    _showdown.Clash(hasWinner, playerWon);
                });
                time += _showdown.ClashSeconds;
            }

            Schedule(time, PlayCollision);

            if (preview.Winner == BattleWinner.Draw)
            {
                Schedule(time + _collisionDelay, PlayDraw);
                time += _bannerGap;
            }
            else
            {
                bool playerWon = preview.Winner == BattleWinner.Player;

                // 프로토타입 순서: 충돌 뒤 키커 승리·피해 상한을 배너로 알리고 나서 광선이 날아간다.
                var damage = preview.Damage;
                if (damage.IsKicker)
                {
                    Schedule(time + _collisionDelay, () => _fx.ShowBanner(_kickerText,
                        string.Format(_kickerSubFormat, UiTieBreakText.Format(damage.TieBreak), damage.Raw), _kickerColor, false));
                    time += _bannerGap;
                }

                if (damage.IsCapped)
                {
                    int percent = Mathf.RoundToInt(_coordinator.MaxHitRatio * 100f);
                    Schedule(time + _collisionDelay, () => _fx.ShowBanner(_maxDamageText,
                        string.Format(_maxDamageSubFormat, damage.Raw, damage.Applied, percent), _maxDamageColor, false));
                    time += _bannerGap;
                }

                Schedule(time + _collisionDelay, () => PlayStream(playerWon));
                time += _collisionDelay + _streamDuration;
            }

            _hitDelay = time;
        }

        // 프로토타입의 passiveFlash: 발동하는 패시브를 하나씩 밝히며 링과 불꽃을 터뜨린다. 끝난 시각을 돌려준다.
        private float SchedulePassiveFlash(float time, bool isPlayer, IReadOnlyList<EffectCardData> passives)
        {
            if (passives == null)
            {
                return time;
            }

            int order = 0;
            for (int i = 0; i < passives.Count; i++)
            {
                var card = passives[i];
                if (card == null || card.IsActive)
                {
                    continue;
                }

                var slot = isPlayer ? (_handView != null ? _handView.GetSlotRect(card) : null)
                    : (_enemyView != null ? _enemyView.GetSlotRect(card) : null);
                if (slot == null)
                {
                    continue;
                }

                order++;
                int number = order;
                Schedule(time, () => PlayPassiveFlash(isPlayer, card, slot, number));
                time += _passiveStep;
                _passiveFlashed = true;
            }

            return time;
        }

        private void PlayPassiveFlash(bool isPlayer, EffectCardData card, RectTransform slot, int number)
        {
            GameAudio.Play(SoundId.EffectPassive);
            if (isPlayer)
            {
                _handView.SetSpotlight(card);
                if (_enemyView != null)
                {
                    _enemyView.SetSpotlight(null);
                }
            }
            else
            {
                _enemyView.SetSpotlight(card);
                if (_handView != null)
                {
                    _handView.SetSpotlight(null);
                }
            }

            bool high = card.Grade == EffectGrade.Epic || card.Grade == EffectGrade.Legend;
            Color color = card.Grade == EffectGrade.Legend ? _legendColor : card.Grade == EffectGrade.Epic ? _epicColor : _wildColor;
            Vector2 position = _spawner.ToLocal(slot);
            _spawner.Ring(position, color, high ? _passiveHighRingSize : _passiveRingSize, high ? _passiveHighRingDuration : _passiveRingDuration);
            _spawner.Burst(position, new[] { color, Color.white }, high ? _passiveHighBurstCount : _passiveBurstCount,
                high ? _passiveHighBurstSpeed : _passiveBurstSpeed);
            _spawner.Popup(position + Vector2.up * _passivePopupLift, string.Format(_passiveFormat, number), color, _supportFontSize);
            Pulse(_activationPulse);

            if (high)
            {
                _fx.Flash(color, _passiveHighFlashOpacity, _passiveHighFlashDuration);
                _spawner.Popup(position + Vector2.up * _passiveRarityLift, card.Grade == EffectGrade.Legend ? _legendPassiveText : _epicPassiveText,
                    color, _supportFontSize);
            }
        }

        private void ClearSpotlight()
        {
            if (_handView != null)
            {
                _handView.SetSpotlight(null);
            }

            if (_enemyView != null)
            {
                _enemyView.SetSpotlight(null);
            }
        }

        // 정산이 끝나면(피해 적용까지 마친 뒤) 지연을 풀어서, 이후 사건은 바로 연출한다.
        private void OnSettled(EffectBattleCoordinator.SettleResult result)
        {
            RefreshHudStatus();

            // 같은 시각의 예약은 넣은 순서대로 실행되므로, 타격 연출 뒤에 HP 숫자가 풀린다.
            Schedule(_hitDelay, () =>
            {
                HoldHpBars(false);
                RefreshMood();
            });

            // 승패 알림은 이 뒤에 오므로, 승패 화면이 타격보다 먼저 뜨지 않게 지연을 기억해 둔다.
            _settleDelay = _hitDelay;
            _hitDelay = 0f;
        }

        private HandFx FindHandFx(HandRank rank)
        {
            foreach (var entry in _handFx)
            {
                if (entry.HandRank == rank)
                {
                    return entry;
                }
            }

            return null;
        }

        private void PlayHandBanner(HandFx handFx, PokerHandResult hand)
        {
            GameAudio.Play(SoundId.BattleBanner);
            bool topTier = handFx.Tier >= 4;

            // 프로토타입: 족보 배너와 함께 점수판의 내 카드가 차례로 통통 튄다.
            if (_showdown != null)
            {
                _showdown.HopMine();
            }

            var cards = _pokerHand != null ? _pokerHand.GetSelectedCards() : null;
            if (_handCutIn == null || !_handCutIn.Play(handFx.HandRank, hand.Name, handFx.EnglishName, hand.Score, cards))
            {
                _fx.ShowBanner(handFx.EnglishName, string.Format(_handBannerSubFormat, hand.Name, hand.Score), handFx.Color, topTier);
            }

            if (handFx.Tier >= _tierConfettiThreshold)
            {
                _spawner.Confetti(topTier ? _topTierConfettiCount : _tierConfettiCount);
                if (topTier)
                {
                    Schedule(_topTierSecondConfettiDelay, () => _spawner.Confetti(_topTierSecondConfettiCount));
                }
            }
        }

        private void PlayCrit(bool isPlayer, int score)
        {
            GameAudio.Play(SoundId.BattleCrit);
            StartHitStop(_critHitStop);
            _fx.Flash(_critFlashColor, _critFlashOpacity, _critFlashDuration);
            _fx.Shake(_critShakePower);
            _fx.ShowBanner(_critText, string.Format(_critSubFormat, isPlayer ? _playerLabel : _enemyLabel, score), _critColor, false);
            // 점수판이 있으면 그 점수 숫자가 최종 점수로 바뀌며 튀고, 별도 그 숫자 자리에서 터진다.
            RectTransform critTarget = isPlayer ? _playerHud : _enemyHud;
            if (_showdown != null)
            {
                _showdown.SetScore(isPlayer, score);
                critTarget = isPlayer ? _showdown.MyScoreRect : _showdown.EnemyScoreRect;
            }

            Vector2 critPosition = _spawner.ToLocal(critTarget);
            _spawner.Ring(critPosition, _critFlashColor, _collisionRingSize, _collisionRingDuration);
            _spawner.Star(critPosition, _critFlashColor, _critStarSize);
        }

        private void Pulse(float amount)
        {
            if (_background != null)
            {
                _background.Pulse(amount);
            }
        }

        private void PlayCollision()
        {
            Pulse(_hitPulse);
            Vector2 center = _spawner.ToLocal(_showdown != null ? _showdown.VersusRect : _eventBox);
            _fx.Flash(Color.white, _collisionFlashOpacity, _collisionFlashDuration);
            _fx.Shake(_collisionShakePower);
            _spawner.Ring(center, Color.white, _collisionRingSize, _collisionRingDuration);
            _spawner.Star(center, _critFlashColor, _collisionStarSize);
            _spawner.Burst(center, _hitBurstColors, _collisionBurstCount, _collisionBurstSpeed);
        }

        private void PlayDraw()
        {
            _fx.ShowBanner(_drawText, _drawSub, _drawColor, false);
        }

        private void PlayStream(bool playerWon)
        {
            Vector2 from = _spawner.ToLocal(playerWon ? _playerHud : _enemyHud);
            Vector2 to = _spawner.ToLocal(playerWon ? _enemyHud : _playerHud);
            _spawner.Stream(from, to, playerWon ? _playerStreamColor : _enemyStreamColor, _streamCount, _streamDuration);
        }

        private void OnHpHealed(bool isPlayer, int amount)
        {
            Schedule(_hitDelay, () => PlayHealed(isPlayer, amount));
        }

        private void HoldHpBars(bool hold)
        {
            SetHold(_playerBar, hold);
            SetHold(_enemyBar, hold);
        }

        private static void SetHold(RectTransform bar, bool hold)
        {
            var view = bar != null ? bar.GetComponent<HpBarView>() : null;
            if (view == null)
            {
                return;
            }

            if (hold)
            {
                view.Hold();
            }
            else
            {
                view.Release();
            }
        }

        // 피해는 사건이 일어난 순간의 HP 비율을 기억해 두었다가, 정산 연출이 끝난 뒤에 보여 준다.
        private void OnHpLost(bool isPlayer, CombatantState state, int amount)
        {
            float afterPercent = Mathf.Clamp(state.Hp * 100f / state.MaxHp, 0f, 100f);
            float beforePercent = Mathf.Clamp((state.Hp + amount) * 100f / state.MaxHp, 0f, 100f);
            int maxHp = state.MaxHp;
            Schedule(_hitDelay, () => PlayHpLost(isPlayer, amount, maxHp, beforePercent, afterPercent));
        }

        private void PlayHpLost(bool isPlayer, int amount, int maxHp, float beforePercent, float afterPercent)
        {
            Pulse(_hitPulse);
            (isPlayer ? _playerHudHit : _enemyHudHit).Play();
            RefreshMood();
            float ratio = amount / (float)maxHp;
            bool heavy = ratio >= _heavyHitRatio;
            StartHitStop(heavy ? _heavyHitStop : _lightHitStop);
            GameAudio.Play(ratio >= _devastatingRatio ? SoundId.HitDevastating : heavy ? SoundId.HitHeavy : SoundId.HitNormal);
            var hud = isPlayer ? _playerHud : _enemyHud;
            Vector2 position = _spawner.ToLocal(hud);
            float power = Mathf.Clamp(_shakePowerBase + ratio * _shakePowerPerRatio, _shakePowerRange.x, _shakePowerRange.y);

            float digitHeight = heavy ? RuneUiKit.GetCharsetHeightCss(_damageDigitSet) * RuneUiKit.Scale * _heavyDamageDigitScale : 0f;
            _spawner.PopupDigits(position, _damageDigitSet, string.Format(_damageDigitFormat, amount), digitHeight,
                string.Format(_damageFormat, amount), isPlayer ? _playerHitColor : _enemyHitColor, heavy ? _heavyDamageFontSize : _damageFontSize);
            _spawner.Ring(position, isPlayer ? _playerHitColor : _enemyHitColor, _ringBaseSize + ratio * _ringSizePerRatio, _ringDuration);
            _spawner.Ring(position, Color.white, _hitInnerRingBase + ratio * _hitInnerRingPerRatio, _hitInnerRingDuration);
            _spawner.Star(position, isPlayer ? _playerHitColor : _enemyHitColor, _hitStarBase + ratio * _hitStarPerRatio);
            _spawner.Burst(position, _hitBurstColors,
                Mathf.Min(_burstMaxCount, _burstBaseCount + Mathf.RoundToInt(ratio * _burstCountPerRatio)),
                _burstBaseSpeed + ratio * _burstSpeedPerRatio);

            _fx.Shake(power);
            _fx.Punch(1f + Mathf.Min(_punchMax, _punchBase + ratio * _punchPerRatio));
            _fx.Flash(isPlayer ? _playerFlashColor : _enemyFlashColor,
                heavy ? _heavyFlashOpacity : _lightFlashOpacity,
                heavy ? _heavyFlashDuration : _lightFlashDuration);
            _spawner.Chunks(isPlayer ? _playerBar : _enemyBar, beforePercent, afterPercent,
                isPlayer ? _playerChunkColor : _enemyChunkColor);

            if (ratio >= _bigHitRatio)
            {
                bool devastating = ratio >= _devastatingRatio;
                Schedule(_bigHitBannerDelay, () => _fx.ShowBanner(devastating ? _devastatingText : _bigHitText,
                    string.Format(_damageSubFormat, amount), _bigHitColor, false));
            }
        }

        private void OnLogged(EffectLogEntry entry)
        {
            switch (entry.Kind)
            {
                case EffectLogKind.BattleStarted:
                    _cutInSeen.Clear();
                    _playerUseOrder = 0;
                    _enemyUseOrder = 0;
                    RefreshMood();
                    break;
                case EffectLogKind.ActiveUsed:
                    PlayActiveUsed(entry.IsPlayer, entry.Card);
                    break;
                case EffectLogKind.Recycled:
                    PopupAtHud(entry.IsPlayer, _recycledPopupText);
                    break;
                case EffectLogKind.ImmuneBlocked:
                    PopupAtHit(entry.IsPlayer, _immunePopupText, _healColor);
                    break;
                case EffectLogKind.DamageReduced:
                    PopupAtHit(entry.IsPlayer, string.Format(_reducedPopupFormat, entry.Value1), _shieldColor);
                    break;
                case EffectLogKind.ShieldBroken:
                    PopupAtHit(entry.IsPlayer, _shieldBrokenPopupText, _disruptColor);
                    break;
                case EffectLogKind.ShieldPierced:
                    PopupAtHit(entry.IsPlayer, _shieldPiercedPopupText, _disruptColor);
                    break;
                case EffectLogKind.RefitReduced:
                    // 상대가 어떤 카드를 줄였는지는 숨긴다(프로토타입도 내 쪽만 알림).
                    if (entry.IsPlayer)
                    {
                        PopupAtHud(true, string.Format(_refitPopupFormat, entry.Card.DisplayName));
                    }

                    break;
                case EffectLogKind.Drafted:
                    // 상대가 무엇을 골랐는지는 숨기므로 내가 영웅·전설을 얻었을 때만 축하한다.
                    if (entry.IsPlayer && entry.Card.Grade >= EffectGrade.Epic)
                    {
                        PlayRarityGet(entry.Card);
                    }

                    break;
            }
        }

        // 막기·감면은 정산 연출에서 광선이 HUD에 닿는 순간(피해가 보이는 때)에 맞춰 그 HUD 위에 띄운다.
        private void PopupAtHit(bool isPlayer, string text, Color color)
        {
            var hud = isPlayer ? _playerHud : _enemyHud;
            Schedule(_hitDelay, () => _spawner.Popup(_spawner.ToLocal(hud), text, color, _supportFontSize));
        }

        // 쿨타임 관련 효과는 발동 연출(컷인 포함)이 끝난 뒤에 HUD 위로 띄워야 읽힌다.
        private void PopupAtHud(bool isPlayer, string text)
        {
            var hud = isPlayer ? _playerHud : _enemyHud;
            Schedule(_cutInBusyFor, () => _spawner.Popup(_spawner.ToLocal(hud), text, _cooldownPopupColor, _supportFontSize));
        }

        // 영웅·전설은 컷인이 먼저 지나가고, 그 뒤에 발동 연출이 터진다. 일반·희귀는 바로 발동한다.
        private void PlayActiveUsed(bool isPlayer, EffectCardData card)
        {
            // 전설은 각성 연출이 터지는 순간에 발동 연출이 이어진다.
            if (card.Grade == EffectGrade.Legend && _awaken != null)
            {
                ScheduleAwaken(isPlayer, card);
                return;
            }

            // 희귀는 컷인 없이 카드가 한 바퀴만 돌고, 정면을 보는 순간 효과가 발동한다.
            if (card.Grade == EffectGrade.Rare && _spin != null)
            {
                float start = _cutInBusyFor;
                _cutInBusyFor += _rareSpinSeconds;
                Schedule(start, () => PlaySpin(isPlayer, card, _rareSpinPosition, _rareSpinScale, _rareSpinTurns, _rareSpinSeconds, _rarePillarColor));
                Schedule(start + _rareSpinSeconds * _spin.LandPortion, () => PlayActivation(isPlayer, card, true));
                return;
            }

            float activationDelay = 0f;
            if (card.Grade >= EffectGrade.Epic)
            {
                activationDelay = ScheduleCutIn(isPlayer, card);
            }

            bool spun = card.Grade == EffectGrade.Epic && _spin != null;
            Schedule(activationDelay, () => PlayActivation(isPlayer, card, spun));
        }

        // 카드는 쓴 사람의 효과 카드 자리에서 떠오른다.
        private void PlaySpin(bool isPlayer, EffectCardData card, Vector2 position, float scale, float turns, float seconds, Color glow)
        {
            if (_spin == null)
            {
                return;
            }

            var slot = isPlayer
                ? (_handView != null ? _handView.GetSlotView(card) : null)
                : (_enemyView != null ? _enemyView.GetSlotView(card) : null);
            Vector3 from = slot != null ? slot.transform.position : _spin.transform.parent.position;
            Sprite back = _enemyHandView != null ? _enemyHandView.BackSprite : null;
            GameAudio.Play(SoundId.CardFlip);
            _spin.Play(card, from, position, scale, turns, seconds, back, glow);
        }

        // 컷인과 같은 줄에 세워서, 여러 장을 연달아 써도 겹치지 않게 한다. 같은 카드를 다시 쓰면 짧게 지나간다.
        private void ScheduleAwaken(bool isPlayer, EffectCardData card)
        {
            bool seen = !_cutInSeen.Add((isPlayer, card));
            float start = _cutInBusyFor;
            _cutInBusyFor += _awaken.GetDuration(seen);

            var slot = isPlayer
                ? (_handView != null ? _handView.GetSlotView(card) : null)
                : (_enemyView != null ? _enemyView.GetSlotView(card) : null);
            Vector3 from = slot != null ? slot.transform.position : _awaken.transform.position;

            Schedule(start, () =>
            {
                GameAudio.Play(SoundId.GradeCutInLegend);
                _awaken.Play(card, from, isPlayer ? _legendSkillText : _rivalLegendText, seen,
                    () => PlayActivation(isPlayer, card));
            });
        }

        // 각성한 그림이 터지는 순간의 번쩍임·흔들림·파편.
        private void OnAwakenImpact()
        {
            GameAudio.Play(SoundId.HitDevastating);
            Pulse(_activationPulse);
            _fx.Flash(Color.white, _awakenFlashOpacity, _awakenFlashDuration);
            _fx.Shake(_awakenShake);
            _spawner.Star(Vector2.zero, _legendColor, _awakenStarSize);
            _spawner.Ring(Vector2.zero, _legendColor, _cutInRingSize, _cutInRingDuration);
            _spawner.Burst(Vector2.zero, new[] { _legendColor, Color.white, _rivalColor }, _cutInBurstCount, _cutInBurstSpeed);
        }

        // 컷인을 줄 세워 예약하고, 발동 연출을 시작할 시각을 돌려준다.
        private float ScheduleCutIn(bool isPlayer, EffectCardData card)
        {
            bool legend = card.Grade == EffectGrade.Legend;

            // 같은 카드를 이미 보여 줬다면 짧게 지나간다.
            bool seen = !_cutInSeen.Add((isPlayer, card));
            float duration = seen ? _shortCutInDuration : legend ? _legendCutInDuration : _epicCutInDuration;
            float start = _cutInBusyFor;
            _cutInBusyFor += duration;

            Color color = isPlayer ? (legend ? _legendColor : _epicColor) : _rivalColor;
            string grade = isPlayer
                ? (legend ? _legendSkillText : _epicSkillText)
                : (legend ? _rivalLegendText : _rivalEpicText);
            Color accent = legend ? _legendColor : _epicColor;

            // 컷인 오브젝트가 씬에 없어도 나머지 연출과 게임 진행은 멈추지 않게 한다.
            if (_cutIn != null)
            {
                Schedule(start, () =>
                {
                    GameAudio.Play(legend ? SoundId.GradeCutInLegend : SoundId.GradeCutInEpic);
                    _cutIn.Show(grade, card.DisplayName, card.Description, color, duration);
                });
            }

            // 영웅은 컷인 띠 옆에서 카드가 커지며 y축으로 두 바퀴 돈다.
            if (!legend)
            {
                Schedule(start, () => PlaySpin(isPlayer, card, _epicSpinPosition, _epicSpinScale, _epicSpinTurns, duration, _epicColor));
            }

            Schedule(start + duration * _cutInFlashAt, () =>
            {
                _fx.Flash(accent, legend ? _legendCutInFlashOpacity : _epicCutInFlashOpacity, _cutInFlashDuration);
                _fx.Shake(legend ? _legendCutInShake : _epicCutInShake);
            });

            if (legend)
            {
                Schedule(start + duration * _cutInRingAt, () =>
                {
                    _spawner.Ring(Vector2.zero, _legendColor, _cutInRingSize, _cutInRingDuration);
                    _spawner.Burst(Vector2.zero, new[] { _legendColor, Color.white, _rivalColor }, _cutInBurstCount, _cutInBurstSpeed);
                });
            }

            return start + duration * _activationAt;
        }

        // 액티브가 발동하는 순간: 이벤트 상자 가운데에서 분류 색 번쩍임·링·파편이 터지고, 카드 자리에도 반응이 간다.
        // 프로토타입 useActive: 내 카드는 가운데 상자로 날아가 "효과 발동!"·순번을 띄우고(flyCard),
        // 상대 카드는 제자리에서 세워지며 이름 팝업과 링이 터진다.
        // spun이면 방금 회전 카드로 카드를 보여 줬으므로, 같은 카드가 다시 날아가지 않게 글자만 띄운다.
        private void PlayActivation(bool isPlayer, EffectCardData card, bool spun = false)
        {
            Color color = GetCategoryColor(card);
            if (!isPlayer)
            {
                _enemyUseOrder++;
                PlayEnemyActivation(card, color);
                return;
            }

            _playerUseOrder++;
            if (spun)
            {
                PlayCenterActivation(color, true, card.Grade);
                return;
            }

            var slot = _handView != null ? _handView.GetSlotView(card) : null;
            if (slot == null || !slot.gameObject.activeInHierarchy)
            {
                PlayCenterActivation(color, true, card.Grade);
                return;
            }

            EnsureCardFly();
            _cardFly.Play(card, slot, _eventBox, _playerUseOrder, () => PlayCenterActivation(color, false, card.Grade));
        }

        // 등급이 높을수록 크게 터진다. 일반은 조용한 링 하나, 희귀는 파란 빛기둥, 영웅(전설)은 보라 빛기둥·겹친 링·별·흔들림이 더해진다.
        private void PlayCenterActivation(Color color, bool withText, EffectGrade grade)
        {
            GameAudio.Play(SoundId.EffectActive);
            Vector2 center = _spawner.ToLocal(_eventBox);
            bool common = grade == EffectGrade.Common;
            bool high = grade >= EffectGrade.Epic;
            float scale = common ? _commonScale : high ? _epicScale : _rareScale;

            _spawner.Ring(center, color, _activationRingSize * scale, _activationRingDuration);
            _spawner.Burst(center, new[] { _activationSparkColor, Color.white, color },
                Mathf.RoundToInt(_activationBurstCount * scale * scale), _activationBurstSpeed * scale);

            if (!common)
            {
                Color gradeColor = high ? _epicColor : _rarePillarColor;
                Pulse(_activationPulse * scale);
                _fx.Flash(high ? _epicColor : color, _activationFlashOpacity * scale, _activationFlashDuration);
                _spawner.Ring(center, Color.white, _activationInnerRingSize * scale, _activationInnerRingDuration);
                _spawner.Pillar(center + Vector2.up * _pillarLift, gradeColor,
                    high ? _epicPillarSize : _rarePillarSize, high ? _epicPillarLife : _rarePillarLife);
            }

            if (high)
            {
                _fx.Punch(_activationPunch);
                _fx.Shake(_epicActivationShake);
                _spawner.Star(center, _epicColor, _epicStarSize);
                for (int i = 1; i <= _epicWaveCount; i++)
                {
                    float size = _activationRingSize * (1f + i * 0.45f);
                    Schedule(i * _epicWaveGap, () => _spawner.Ring(center, _epicColor, size, _activationRingDuration));
                }
            }

            // 카드가 날아오지 못한 경우에만 글자를 가운데에 띄운다. 날아온 카드에는 배지가 따로 붙는다.
            if (withText)
            {
                _spawner.Popup(center, _activatedText, color, _activationFontSize);
            }
        }

        private void PlayEnemyActivation(EffectCardData card, Color color)
        {
            GameAudio.Play(SoundId.EffectActive);
            var slot = _enemyView != null ? _enemyView.GetSlotView(card) : null;
            if (slot == null)
            {
                return;
            }

            slot.PlayReveal();
            Vector2 position = _spawner.ToLocal((RectTransform)slot.transform);
            _spawner.Popup(position, string.Format(_enemyActivatedFormat, card.DisplayName), _enemyActivatedColor, _slotPopupFontSize);
            _spawner.Ring(position, color, _enemySlotRingSize, _enemySlotRingDuration);
            _spawner.Burst(position, new[] { color, Color.white }, _enemySlotBurstCount, _enemySlotBurstSpeed);
        }

        private void EnsureCardFly()
        {
            if (_cardFly != null)
            {
                return;
            }

            // 날아가는 카드는 다른 연출(링·파편)과 같은 층에 둔다. 글꼴은 카드 슬롯이 쓰는 것을 그대로 쓴다.
            var text = _handView.GetComponentInChildren<Text>(true);
            _cardFly = UiFxCardFly.Create((RectTransform)_spawner.transform, text != null ? text.font : null);
        }

        private Color GetCategoryColor(EffectCardData card)
        {
            var category = card.Category;
            if (category.HasFlag(EffectCategory.Attack))
            {
                return _attackColor;
            }

            if (category.HasFlag(EffectCategory.Disrupt))
            {
                return _disruptColor;
            }

            if (category.HasFlag(EffectCategory.Defense) || category.HasFlag(EffectCategory.Utility))
            {
                return _supportColor;
            }

            return category.HasFlag(EffectCategory.Wild) ? _wildColor : _otherColor;
        }

        // 영웅·전설을 얻었을 때의 축하: 번쩍임, 흔들림, 겹친 링, 파편, 전설은 색종이까지.
        private void PlayRarityGet(EffectCardData card)
        {
            GameAudio.Play(card.Grade == EffectGrade.Legend ? SoundId.GradeGetLegend : SoundId.GradeGetEpic);
            bool legend = card.Grade == EffectGrade.Legend;

            // 전설 획득은 각성 연출로 보여 주고, 터진 뒤에 색종이가 흩날린다.
            if (legend && _awaken != null)
            {
                _awaken.Play(card, _awaken.transform.position, _legendGetText, false, () =>
                {
                    _spawner.Confetti(_legendGetConfettiCount);
                    Schedule(_legendGetSecondConfettiDelay, () => _spawner.Confetti(_legendGetSecondConfettiCount));
                });
                return;
            }

            Color accent = legend ? _legendColor : _epicColor;

            _fx.Flash(accent, _getFlashOpacity, _getFlashDuration);
            _fx.Shake(legend ? _legendGetShake : _epicGetShake);
            _spawner.Ring(Vector2.zero, accent, _getRingSize, _getRingDuration);
            Schedule(_getInnerRingDelay, () => _spawner.Ring(Vector2.zero, Color.white, _getInnerRingSize, _getInnerRingDuration));
            _spawner.Burst(Vector2.zero, new[] { accent, Color.white, _enemyHitColor }, legend ? _legendGetBurstCount : _epicGetBurstCount, _getBurstSpeed);

            if (legend)
            {
                _spawner.Confetti(_legendGetConfettiCount);
                Schedule(_legendGetSecondConfettiDelay, () => _spawner.Confetti(_legendGetSecondConfettiCount));
            }

            // 카드가 가운데에 뒤집히며 뜨는 것이 프로토타입 획득 화면의 중심이다. 오브젝트가 없으면 나머지만 보여 준다.
            if (_getCard != null)
            {
                _getCard.Show(card);
            }

            _fx.ShowBanner(legend ? _legendGetText : _epicGetText, string.Format(_getSubFormat, card.DisplayName), accent, legend);
        }

        // 고른 카드가 손패 슬롯으로 날아와 앉고, 앉을 즈음에 금색 링과 불꽃이 터진다.
        private void OnCardEquipped(Vector3 worldFrom, EffectCardData card)
        {
            GameAudio.Play(SoundId.UiWhoosh);
            if (_handView == null)
            {
                return;
            }

            var slot = _handView.GetSlotView(card);
            if (slot == null)
            {
                return;
            }

            slot.PlayArrive(worldFrom);
            var rect = (RectTransform)slot.transform;
            Schedule(_equipBurstDelay, () =>
            {
                Vector2 position = _spawner.ToLocal(rect);
                _spawner.Ring(position, _equipColor, _equipRingSize, _equipRingDuration);
                _spawner.Burst(position, _equipBurstColors, _equipBurstCount, _equipBurstSpeed);
            });
        }

        // 드래프트 카드가 공개되는 순간 그 자리에서 터진다. 일반·희귀는 조용히 넘어가고 영웅·전설만 연출한다.
        private void OnCardRevealed(RectTransform slot, EffectCardData card)
        {
            if (card.Grade < EffectGrade.Epic)
            {
                return;
            }

            bool legend = card.Grade == EffectGrade.Legend;
            Color accent = legend ? _legendColor : _epicColor;
            Vector2 position = _spawner.ToLocal(slot);
            GameAudio.Play(legend ? SoundId.GradeRevealLegend : SoundId.GradeRevealEpic);

            _fx.Flash(legend ? _legendRevealFlashColor : _epicRevealFlashColor,
                legend ? _legendRevealFlashOpacity : _epicRevealFlashOpacity,
                legend ? _legendRevealFlashDuration : _epicRevealFlashDuration);
            _spawner.Ring(position, accent, legend ? _legendRevealRingSize : _epicRevealRingSize,
                legend ? _legendRevealRingDuration : _epicRevealRingDuration);
            _spawner.Burst(position, new[] { accent, Color.white, _legendRevealFlashColor },
                legend ? _legendRevealBurstCount : _epicRevealBurstCount,
                legend ? _legendRevealBurstSpeed : _epicRevealBurstSpeed);

            if (legend)
            {
                _spawner.Star(position, accent, _legendRevealStarSize);
                _fx.Shake(_legendRevealShake);
            }
        }

        private void PlayHealed(bool isPlayer, int amount)
        {
            GameAudio.Play(SoundId.Heal);
            Vector2 position = _spawner.ToLocal(isPlayer ? _playerHud : _enemyHud);
            RefreshMood();
            _spawner.PopupDigits(position, _healDigitSet, string.Format(_healDigitFormat, amount), 0f,
                string.Format(_healFormat, amount), _healColor, _supportFontSize);
            _spawner.Sparkle(isPlayer ? _playerHud : _enemyHud, _healSparkleColor, _healSparkleCount);
        }

        private void PlayShield(bool isPlayer, int amount, string format)
        {
            GameAudio.Play(format == _shieldAddedFormat ? SoundId.BattleShieldGain : SoundId.BattleShieldBreak);
            Vector2 position = _spawner.ToLocal(isPlayer ? _playerHud : _enemyHud);
            _spawner.Popup(position, string.Format(format, amount), _shieldColor, _supportFontSize);
            _spawner.Bubble(isPlayer ? _playerHud : _enemyHud, _shieldColor);
        }
    }
}
