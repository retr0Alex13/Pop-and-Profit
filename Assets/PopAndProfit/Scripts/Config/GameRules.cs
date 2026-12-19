using System;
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
        [Header("Campaign V3")]
        [SerializeField] private bool v3;
        [SerializeField, Min(0)] private int campaignBalance = 10;
        [SerializeField, Min(1)] private int glassPriceCents = 500, glassRefundCents = 700;
        [SerializeField, Min(1)] private int canFee = 50, glassFee = 300;
        [SerializeField, Min(0)] private int canOpenings = 50, glassOpenings = 500;
        [SerializeField, Min(1)] private int standardCrate = 24, glassCrate = 12;
        [SerializeField] private Material supplyCrateMaterial;
        internal Material SupplyCrateMaterial => supplyCrateMaterial;
        [Header("Million Dollar Campaign")]
        [SerializeField] private bool millionDollarCampaign;
        [SerializeField, Min(1)] private int promotionOpeningTarget = 10000;
        [SerializeField, Range(1, 100)] private int jackpotEarliestPercent = 75;
        [SerializeField] private OrdinaryReward[] ordinaryRewards =
        {
            new OrdinaryReward(0, 7309),
            new OrdinaryReward(3, 2300),
            new OrdinaryReward(10, 300),
            new OrdinaryReward(25, 80),
            new OrdinaryReward(100, 10),
            new OrdinaryReward(500, 1)
        };
        [Header("Session persistence")]
        [SerializeField, Min(15)] private int autosaveSeconds = 120;
        public int AutosaveSeconds => Mathf.Max(15, autosaveSeconds);

        [Header("Manual opening")]
        [SerializeField, Min(.1f)] private float plasticSeconds = 2f, canSeconds = .5f, glassSeconds = 1f;
        [SerializeField, Min(.01f)] private float[] openingFactors = { 1f, .8f, .6f, .4f, .2f };
        [SerializeField, Min(1)] private int[] openingPrices = { 10, 25, 75, 150 };

        [Header("Factory upgrades")]
        [SerializeField] private UpgradeDefinition[] factoryUpgrades = UpgradeDefinition.Defaults();
        public System.Collections.Generic.IReadOnlyList<UpgradeDefinition> FactoryUpgrades => factoryUpgrades;
        public bool V3 => v3;
        public bool MillionDollarCampaign => millionDollarCampaign;
        public int CampaignVersion => millionDollarCampaign ? 4 : v3 ? 3 : 2;
        public int PromotionOpeningTarget => Mathf.Max(1, promotionOpeningTarget);
        internal int FirstJackpotOpening => (int)Math.Ceiling(PromotionOpeningTarget * (decimal)Mathf.Clamp(jackpotEarliestPercent, 1, 100) / 100m);

        [Serializable]
        private struct OrdinaryReward
        {
            [SerializeField, Min(0)] private int reward;
            [SerializeField, Min(0)] private int weight;
            public int Reward => Mathf.Clamp(reward, 0, CodeLedger.GrandPrize - 1);
            public int Weight => Mathf.Max(0, weight);

            public OrdinaryReward(int reward, int weight)
            {
                this.reward = reward;
                this.weight = weight;
            }
        }

        internal int RollOrdinaryReward(double roll)
        {
            long totalWeight = 0;
            foreach (OrdinaryReward reward in ordinaryRewards)
            {
                totalWeight += reward.Weight;
            }

            double remainingWeight = roll * totalWeight;
            foreach (OrdinaryReward reward in ordinaryRewards)
            {
                remainingWeight -= reward.Weight;
                if (remainingWeight < 0d)
                {
                    return reward.Reward;
                }
            }
            return 0;
        }
        public int RequiredOpenings(ContainerType type) => type == ContainerType.Glass ? glassOpenings : type == ContainerType.TinCan ? canOpenings : 0;
        public int ContractFee(ContainerType type) => type == ContainerType.Glass ? glassFee : type == ContainerType.TinCan ? canFee : 0;
        public int CrateSize(ContainerType type) => type == ContainerType.Glass ? glassCrate : standardCrate;
        public float CycleSeconds(ContainerType type) => type == ContainerType.Glass ? glassSeconds : type == ContainerType.TinCan ? canSeconds : BaseOpeningDuration;
        public decimal GetPurchasePrice(ContainerType type)
        {
            if (type == ContainerType.Glass) return Mathf.Max(1, glassPriceCents) / 100m;
            return type == ContainerType.TinCan ? Mathf.Max(1, tinCanPriceCents) / 100m : BottlePrice;
        }
        public decimal GetRecycleValue(ContainerType type)
        {
            if (type == ContainerType.Glass) return Mathf.Max(1, glassRefundCents) / 100m;
            return type == ContainerType.TinCan ? Mathf.Max(1, tinCanRecycleCents) / 100m : RecycleValue;
        }
        public int StartingBalance => Mathf.Max(0, v3 ? campaignBalance : startingBalance);
        public int BottlePrice => Mathf.Max(1, bottlePrice);
        public int RecycleValue => Mathf.Max(BottlePrice, recycleValue);
        [SerializeField] private int[] upgradePrices = { 4, 10, 20 };
        [SerializeField, Min(1)] private int baseCarryCapacity = 2;
        [SerializeField, Min(1)] private int carryIncrease = 2;
        [SerializeField, Min(1f)] private float baseMovementSpeed = 4f;
        [SerializeField, Min(.1f)] private float movementIncrease = .8f;
        [SerializeField, Min(.15f)] private float baseOpeningDuration = 2f;

        public int MaximumUpgradeLevel => upgradePrices.Length;
        public int BaseCarryCapacity => v3 ? 1 : Mathf.Max(1, baseCarryCapacity);
        public int CarryIncrease => Mathf.Max(1, carryIncrease);
        public float BaseMovementSpeed => Mathf.Max(1f, baseMovementSpeed);
        public float MovementIncrease => Mathf.Max(.1f, movementIncrease);
        public float BaseOpeningDuration => Mathf.Max(.15f, v3 ? plasticSeconds : baseOpeningDuration);
        public int MaximumOpeningLevel => Mathf.Clamp(openingFactors.Length - 1, 0, Mathf.Min(4, openingPrices.Length));

        public float OpeningSeconds(ContainerType type, int level)
        {
            float factor = openingFactors.Length == 0 ? 1f : openingFactors[Mathf.Clamp(level, 0, MaximumOpeningLevel)];
            return Mathf.Max(.01f, CycleSeconds(type) * factor);
        }

        public int OpeningPrice(int currentLevel)
        {
            return currentLevel >= 0 && currentLevel < MaximumOpeningLevel ? Mathf.Max(1, openingPrices[currentLevel]) : 0;
        }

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



