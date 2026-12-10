using UnityEngine;

namespace PopAndProfit
{
    [CreateAssetMenu(menuName = "Pop & Profit/Game Rules")]
    public sealed class GameRules : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float smallRewardChance = .28f;
        [SerializeField, Range(0f, 1f)] private float rareRewardChance = .02f;
        [SerializeField, Range(0f, 1f)] private float jackpotChance = .000001f;
        [SerializeField, Min(1)] private int smallReward = 3;
        [SerializeField, Min(1)] private int rareReward = 25;
        [SerializeField, Min(1)] private int jackpotReward = 1000000;
        [SerializeField, Min(0)] private int startingBalance = 20;
        [SerializeField, Min(1)] private int bottlePrice = 1;
        [SerializeField, Min(1)] private int recycleValue = 1;
        [SerializeField, Min(1)] private int tinCanPriceCents = 150;
        [SerializeField, Min(1)] private int tinCanRecycleCents = 200;
        public decimal GetPurchasePrice(ContainerType type)
        {
            return type == ContainerType.TinCan ? Mathf.Max(1, tinCanPriceCents) / 100m : BottlePrice;
        }
        public decimal GetRecycleValue(ContainerType type)
        {
            return type == ContainerType.TinCan ? Mathf.Max(1, tinCanRecycleCents) / 100m : RecycleValue;
        }
        public int StartingBalance => Mathf.Max(0, startingBalance);
        public int BottlePrice => Mathf.Max(1, bottlePrice);
        public int RecycleValue => Mathf.Max(BottlePrice, recycleValue);
        [SerializeField] private int[] upgradePrices = { 4, 10, 20 };
        [SerializeField, Min(1)] private int baseCarryCapacity = 2;
        [SerializeField, Min(1)] private int carryIncrease = 2;
        [SerializeField, Min(1f)] private float baseMovementSpeed = 4f;
        [SerializeField, Min(.1f)] private float movementIncrease = .8f;
        [SerializeField, Min(.15f)] private float baseOpeningDuration = 2f;
        [SerializeField, Min(.1f)] private float openingIncrease = .5f;
        public int MaximumUpgradeLevel => upgradePrices.Length;
        public int BaseCarryCapacity => Mathf.Max(1, baseCarryCapacity);
        public int CarryIncrease => Mathf.Max(1, carryIncrease);
        public float BaseMovementSpeed => Mathf.Max(1f, baseMovementSpeed);
        public float MovementIncrease => Mathf.Max(.1f, movementIncrease);
        public float BaseOpeningDuration => Mathf.Max(.15f, baseOpeningDuration);
        public float OpeningIncrease => Mathf.Max(.1f, openingIncrease);
        public int GetUpgradePrice(int level)
        {
            return level >= 0 && level < upgradePrices.Length ? Mathf.Max(1, upgradePrices[level]) : 0;
        }
        public int RollReward(double roll)
        {
            if (roll < Mathf.Clamp01(jackpotChance))
            {
                return Mathf.Max(1, jackpotReward);
            }
            if (roll < Mathf.Clamp01(jackpotChance + rareRewardChance))
            {
                return Mathf.Max(1, rareReward);
            }
            return roll < Mathf.Clamp01(jackpotChance + rareRewardChance + smallRewardChance) ? Mathf.Max(1, smallReward) : 0;
        }
    }
}



