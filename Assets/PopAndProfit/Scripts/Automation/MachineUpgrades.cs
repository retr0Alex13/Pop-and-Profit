using UnityEngine;

namespace PopAndProfit
{
    [DisallowMultipleComponent]
    public sealed class MachineUpgrades : MonoBehaviour
    {
        [SerializeField] private float[] durations = { 3f, 2f, 1f };
        [SerializeField] private int[] capacities = { 5, 10, 20 };
        [SerializeField] private int[] speedPrices = { 200, 400 };
        [SerializeField] private int[] capacityPrices = { 150, 300 };
        [SerializeField, Min(0)] private int speedLevel;
        [SerializeField, Min(0)] private int capacityLevel;

        public int SpeedLevel => speedLevel + 1;
        public int CapacityLevel => capacityLevel + 1;
        public float Duration => durations == null || durations.Length == 0 ? 3f : Mathf.Max(.05f, durations[Mathf.Clamp(speedLevel, 0, durations.Length - 1)]);
        public int Capacity => capacities == null || capacities.Length == 0 ? 5 : Mathf.Max(1, capacities[Mathf.Clamp(capacityLevel, 0, capacities.Length - 1)]);
        public bool CanUpgradeSpeed => durations != null && speedLevel + 1 < durations.Length && speedPrices != null && speedLevel < speedPrices.Length;
        public bool SupportsCapacityUpgrades => GetComponent<ContainerOpeningMachine>() == null && GetComponent<CodeScanner>() == null;
        public bool CanUpgradeCapacity => SupportsCapacityUpgrades && capacities != null && capacityLevel + 1 < capacities.Length && capacityPrices != null && capacityLevel < capacityPrices.Length;
        public decimal SpeedUpgradePrice => CanUpgradeSpeed ? Mathf.Max(0, speedPrices[speedLevel]) : 0m;
        public decimal CapacityUpgradePrice => CanUpgradeCapacity ? Mathf.Max(0, capacityPrices[capacityLevel]) : 0m;

        public bool TryUpgradeSpeed(GameEconomy economy)
        {
            if (!CanUpgradeSpeed || !TryPay(economy, SpeedUpgradePrice)) { return false; }
            speedLevel++;
            return true;
        }

        public bool TryUpgradeCapacity(GameEconomy economy)
        {
            if (!CanUpgradeCapacity || !TryPay(economy, CapacityUpgradePrice)) { return false; }
            capacityLevel++;
            return true;
        }

        public void Configure(float[] processingDurations, int[] bufferCapacities, int[] processingPrices, int[] bufferPrices)
        {
            durations = processingDurations == null ? new float[0] : (float[])processingDurations.Clone();
            capacities = bufferCapacities == null ? new int[0] : (int[])bufferCapacities.Clone();
            speedPrices = processingPrices == null ? new int[0] : (int[])processingPrices.Clone();
            capacityPrices = bufferPrices == null ? new int[0] : (int[])bufferPrices.Clone();
            speedLevel = Mathf.Clamp(speedLevel, 0, Mathf.Max(0, durations.Length - 1));
            capacityLevel = Mathf.Clamp(capacityLevel, 0, Mathf.Max(0, capacities.Length - 1));
        }

        private static bool TryPay(GameEconomy economy, decimal price)
        {
            return economy != null && economy.Wallet != null && (price == 0m || economy.Wallet.TrySpend(price));
        }
    }
}
