using UnityEngine;

namespace PopAndProfit
{
    public enum UpgradeType
    {
        CarryCapacity, MovementSpeed, OpeningSpeed
    }
    public sealed class PlayerUpgrades : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerMovement movement;
        private static readonly int[] MultiSizes = { 1, 2, 3, 4, 6 };
        private static readonly int[] MultiPrices = { 50, 150, 300, 600 };
        private int multiLevel;
        internal bool HasPurchasedUpgrade => multiLevel > 0 || levels[0] > 0 || levels[1] > 0 || levels[2] > 0;
        public bool IsCampaign => rules != null && rules.V3;
        public bool CanIncreaseBatch => multiLevel < MultiPrices.Length &&
            MultiSizes[multiLevel + 1] <= GetValue(UpgradeType.CarryCapacity, rules.MaximumUpgradeLevel);
        public string MultiTitle => CanIncreaseBatch ? $"Одночасно ×{MultiSizes[multiLevel + 1]} / ${MultiPrices[multiLevel]}" :
            $"Одночасно ×{MultiSizes[multiLevel]} / MAX";
        public void BuyMulti()
        {
            if (!IsCampaign || !CanIncreaseBatch) return;
            int price = MultiPrices[multiLevel];
            if (!economy.Wallet.TrySpend(price))
            {
                Feedback = "Бракує коштів на одночасне відкривання.";
                return;
            }
            multiLevel++;
            economy.Statistics.RecordUpgradePurchase(price);
            Apply();
            Feedback = "Одночасне відкривання доступне. Tab — перемикати коди.";
        }
        public void BuyMemory(HandheldCodeScanner scanner)
        {
            Feedback = scanner == null ? "Придбайте сканер у розділі «Інструменти»." :
                scanner.UpgradeMemory() ? "Сканер покращено." : "Покращення недоступне або бракує коштів.";
        }
        private readonly int[] levels = new int[3];
        public string Feedback { get; private set; } = "Покращення діють одразу.";
        public int GetLevel(UpgradeType type)
        {
            return levels[(int)type];
        }
        public int GetPrice(UpgradeType type)
        {
            return type == UpgradeType.OpeningSpeed ? rules.OpeningPrice(GetLevel(type)) : rules.GetUpgradePrice(GetLevel(type));
        }
        public bool IsMaximum(UpgradeType type)
        {
            return GetLevel(type) >= (type == UpgradeType.OpeningSpeed ? MaximumOpeningLevel : rules.MaximumUpgradeLevel);
        }
        public int MaximumOpeningLevel => rules.MaximumOpeningLevel;
        public float OpeningSeconds(ContainerType type, int level) => rules.OpeningSeconds(type, level);

        public float GetValue(UpgradeType type, int level)
        {
            switch (type)
            {
                case UpgradeType.CarryCapacity:
                    return rules.BaseCarryCapacity + level * rules.CarryIncrease;
                case UpgradeType.MovementSpeed:
                    return rules.BaseMovementSpeed + level * rules.MovementIncrease;
                default:
                    return OpeningSeconds(ContainerType.Bottle, level);
            }
        }
        private void Start()
        {
            Apply();
        }
        public bool Buy(UpgradeType type)
        {
            if (IsMaximum(type))
            {
                Feedback = "Досягнуто максимального рівня.";
                return false;
            }
            int price = GetPrice(type);
            if (!economy.Wallet.TrySpend(price))
            {
                Feedback = "Недостатньо коштів.";
                return false;
            }
            levels[(int)type]++;
            economy.Statistics.RecordUpgradePurchase(price);
            Apply();
            Feedback = "Покращення застосовано.";
            return true;
        }
        internal int[] CaptureLevels() => (int[])levels.Clone();
        internal int MultiOpeningLevel => multiLevel;

        internal int SavedCapacity(int[] savedLevels) =>
            rules.BaseCarryCapacity + savedLevels[(int)UpgradeType.CarryCapacity] * rules.CarryIncrease;

        internal bool CanRestore(int[] savedLevels, int savedMulti)
        {
            return savedLevels != null && savedLevels.Length == levels.Length &&
                savedLevels[0] >= 0 && savedLevels[0] <= rules.MaximumUpgradeLevel &&
                savedLevels[1] >= 0 && savedLevels[1] <= rules.MaximumUpgradeLevel &&
                savedLevels[2] >= 0 && savedLevels[2] <= rules.MaximumOpeningLevel &&
                savedMulti >= 0 && savedMulti < MultiSizes.Length;
        }

        internal void RestoreState(int[] savedLevels, int savedMulti)
        {
            System.Array.Copy(savedLevels, levels, levels.Length);
            multiLevel = savedMulti;
            Apply();
        }

        private void Apply()
        {
            int openingLevel = GetLevel(UpgradeType.OpeningSpeed);
            inventory.ConfigureBatch(rules, MultiSizes[multiLevel], openingLevel);
            inventory.SetCapacity(rules.BaseCarryCapacity + GetLevel(UpgradeType.CarryCapacity) * rules.CarryIncrease);
            movement.SetMovementSpeed(rules.BaseMovementSpeed + GetLevel(UpgradeType.MovementSpeed) * rules.MovementIncrease);
            inventory.SetOpeningDuration(OpeningSeconds(ContainerType.Bottle, openingLevel));
        }
    }
}
