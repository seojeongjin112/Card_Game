using UnityEngine;

namespace Effect_Card
{
    // 밸런스를 코드 수정 없이 조정하려고 효과 카드 관련 수치를 한곳에 모은다.
    [CreateAssetMenu(fileName = "EffectRuleSet", menuName = "CardGame/Effect Rule Set")]
    public class EffectRuleSet : ScriptableObject
    {
        [SerializeField] private int _deckMax = 26;
        [SerializeField] private int _epicMax = 6;
        [SerializeField] private int _legendMax = 2;
        [SerializeField] private int _baseSlots = 5;
        [SerializeField] private int _starterCount = 3;
        [SerializeField] private int _draftOfferCount = 3;
        [SerializeField] private float _critChanceCap = 40f;
        [SerializeField] private float _critMultiplier = 1.5f;
        [SerializeField] private float _damageReductionCap = 80f;
        [SerializeField] private float _drawWeightFactor = 0.35f;
        [SerializeField] private float _maxHitRatio = 0.5f;
        [SerializeField] private int _kickerDamage = 3;

        public int DeckMax => _deckMax;
        public int EpicMax => _epicMax;
        public int LegendMax => _legendMax;
        public int BaseSlots => _baseSlots;
        public int StarterCount => _starterCount;
        public int DraftOfferCount => _draftOfferCount;

        // 일격을 여러 장 겹쳐도 치명타가 사실상 확정되지 않도록 확률에 상한을 둔다.
        public float CritChanceCap => _critChanceCap;
        public float CritMultiplier => _critMultiplier;

        // 감면이 100%에 가까워져 피해가 사라지는 것을 막는다.
        public float DamageReductionCap => _damageReductionCap;

        // 가중치 카드가 몇 장 겹쳐도 한 문양만 나오지 않도록 카드 값에 곱하는 완충 계수다.
        public float DrawWeightFactor => _drawWeightFactor;

        // 점수 차가 아무리 커도 한 번의 쇼다운으로는 상대 최대 HP의 이 비율까지만 깎는다. 한 방에 끝나는 판을 막는다.
        public float MaxHitRatio => _maxHitRatio;

        // 점수가 같아 숫자·키커로 이겼을 때는 점수 차가 0이므로 정해진 피해를 준다.
        public int KickerDamage => _kickerDamage;
    }
}
