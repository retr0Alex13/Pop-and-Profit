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
        private readonly int[] levels = new int[3];
        public string Feedback { get; private set; } = "Upgrades apply immediately. Each has three levels.";
        public int GetLevel(UpgradeType type)
        {
            return levels[(int)type];
        }
        public int GetPrice(UpgradeType type)
        {
            return rules.GetUpgradePrice(GetLevel(type));
        }
        public bool IsMaximum(UpgradeType type)
        {
            return GetLevel(type) >= rules.MaximumUpgradeLevel;
        }
        public float GetValue(UpgradeType type, int level)
        {
            switch (type)
            {
                case UpgradeType.CarryCapacity:
                    return rules.BaseCarryCapacity + level * rules.CarryIncrease;
                case UpgradeType.MovementSpeed:
                    return rules.BaseMovementSpeed + level * rules.MovementIncrease;
                default:
                    return rules.BaseOpeningDuration / (1f + level * rules.OpeningIncrease);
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
                Feedback = "This upgrade is at maximum level.";
                return false;
            }
            if (!economy.Wallet.TrySpend(GetPrice(type)))
            {
                Feedback = "Not enough money for this upgrade.";
                return false;
            }
            levels[(int)type]++;
            Apply();
            Feedback = "Upgrade purchased and applied.";
            return true;
        }
        private void Apply()
        {
            inventory.SetCapacity(rules.BaseCarryCapacity + GetLevel(UpgradeType.CarryCapacity) * rules.CarryIncrease);
            movement.SetMovementSpeed(rules.BaseMovementSpeed + GetLevel(UpgradeType.MovementSpeed) * rules.MovementIncrease);
            inventory.SetOpeningDuration(rules.BaseOpeningDuration / (1f + GetLevel(UpgradeType.OpeningSpeed) * rules.OpeningIncrease));
        }
    }
}



