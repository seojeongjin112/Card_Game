using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Poker_Card
{
    // 이어하기용 전투 저장본. 라운드가 시작된 순간(드래프트·패 배분 직후)의 상태를 담는다.
    // 라운드 도중에 나가면 그 라운드 처음으로 돌아오므로, 리롤·액티브 사용 같은 라운드 안의 진행은 담지 않는다.
    // JsonUtility로 파일에 쓰려고 카드는 (문양, 숫자) 쌍으로만 적는다.
    [Serializable]
    public class BattleSaveData
    {
        [SerializeField] private int _version;
        [SerializeField] private EnemyDifficulty _difficulty;
        [SerializeField] private int _round;
        [SerializeField] private BattleSideSave _player = new BattleSideSave();
        [SerializeField] private BattleSideSave _enemy = new BattleSideSave();

        public int Version { get => _version; set => _version = value; }
        public EnemyDifficulty Difficulty { get => _difficulty; set => _difficulty = value; }
        public int Round { get => _round; set => _round = value; }
        public BattleSideSave Player => _player;
        public BattleSideSave Enemy => _enemy;
    }

    [Serializable]
    public class BattleSideSave
    {
        [SerializeField] private int _hp;
        [SerializeField] private int _shield;
        [SerializeField] private bool _immune;
        [SerializeField] private bool _undyingUsed;
        [SerializeField] private int _stormRounds;
        [SerializeField] private bool _pendingConfuse;
        [SerializeField] private List<DotSave> _dots = new List<DotSave>();
        [SerializeField] private List<CardKey> _pool = new List<CardKey>();
        [SerializeField] private List<CardKey> _equipped = new List<CardKey>();
        [SerializeField] private List<CooldownSave> _cooldowns = new List<CooldownSave>();
        [SerializeField] private bool _hasLastUsed;
        [SerializeField] private CardKey _lastUsed;
        [SerializeField] private List<CardKey> _revealed = new List<CardKey>();
        [SerializeField] private List<CardKey> _draftOffer = new List<CardKey>();
        [SerializeField] private int _smeltStack;
        [SerializeField] private int _counterBonus;
        [SerializeField] private int _extraRerolls;
        [SerializeField] private List<CardKey> _pokerHand = new List<CardKey>();

        public int Hp { get => _hp; set => _hp = value; }
        public int Shield { get => _shield; set => _shield = value; }
        public bool Immune { get => _immune; set => _immune = value; }
        public bool UndyingUsed { get => _undyingUsed; set => _undyingUsed = value; }
        public int StormRounds { get => _stormRounds; set => _stormRounds = value; }
        public bool PendingConfuse { get => _pendingConfuse; set => _pendingConfuse = value; }
        public List<DotSave> Dots => _dots;
        public List<CardKey> Pool => _pool;
        public List<CardKey> Equipped => _equipped;
        public List<CooldownSave> Cooldowns => _cooldowns;
        public bool HasLastUsed { get => _hasLastUsed; set => _hasLastUsed = value; }
        public CardKey LastUsed { get => _lastUsed; set => _lastUsed = value; }
        public List<CardKey> Revealed => _revealed;
        public List<CardKey> DraftOffer => _draftOffer;
        public int SmeltStack { get => _smeltStack; set => _smeltStack = value; }
        public int CounterBonus { get => _counterBonus; set => _counterBonus = value; }
        public int ExtraRerolls { get => _extraRerolls; set => _extraRerolls = value; }
        public List<CardKey> PokerHand => _pokerHand;
    }

    [Serializable]
    public struct CardKey
    {
        [SerializeField] private Suit _suit;
        [SerializeField] private Rank _rank;

        public CardKey(Suit suit, Rank rank)
        {
            _suit = suit;
            _rank = rank;
        }

        public Suit Suit => _suit;
        public Rank Rank => _rank;
    }

    [Serializable]
    public struct CooldownSave
    {
        [SerializeField] private CardKey _card;
        [SerializeField] private int _turns;

        public CooldownSave(CardKey card, int turns)
        {
            _card = card;
            _turns = turns;
        }

        public CardKey Card => _card;
        public int Turns => _turns;
    }

    [Serializable]
    public struct DotSave
    {
        [SerializeField] private int _damage;
        [SerializeField] private int _turns;
        [SerializeField] private bool _hasSource;
        [SerializeField] private CardKey _source;

        public DotSave(int damage, int turns, bool hasSource, CardKey source)
        {
            _damage = damage;
            _turns = turns;
            _hasSource = hasSource;
            _source = source;
        }

        public int Damage => _damage;
        public int Turns => _turns;
        public bool HasSource => _hasSource;
        public CardKey Source => _source;
    }
}
