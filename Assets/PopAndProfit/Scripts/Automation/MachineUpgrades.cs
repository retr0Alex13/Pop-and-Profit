using System;
using UnityEngine;

namespace PopAndProfit
{
    // Each machine caches only its effective settings. The campaign owns all purchases.
    [DisallowMultipleComponent]
    public sealed class MachineUpgrades : MonoBehaviour
    {
        // Keep existing prefab defaults available for unbound test fixtures.
        [SerializeField] private float[] durations = { 3f };
        [SerializeField] private int[] capacities = { 5 };

        private GlobalUpgrades campaign;
        private EquipmentKind kind;
        private Action<GlobalUpgrades> apply;
        private bool subscribed;
        private bool fixture;
        private float duration;
        private int capacity;

        public int SpeedLevel { get; private set; } = 1;
        public int CapacityLevel { get; private set; } = 1;
        public float Duration => duration > 0 ? duration : durations.Length > 0 ? Mathf.Max(.05f, durations[0]) : 3f;
        public int Capacity => capacity > 0 ? capacity : capacities.Length > 0 ? Mathf.Max(1, capacities[0]) : 5;
        public bool SupportsCapacityUpgrades => kind == EquipmentKind.Hopper || kind == EquipmentKind.Recycler;

        internal static MachineUpgrades Bind(Component owner, GameEconomy economy, EquipmentKind kind, Action<GlobalUpgrades> apply)
        {
            if (!owner.TryGetComponent(out MachineUpgrades settings))
                settings = owner.gameObject.AddComponent<MachineUpgrades>();
            settings.Unsubscribe();
            settings.campaign = economy != null ? economy.Upgrades : null;
            settings.kind = kind;
            settings.apply = apply;
            settings.Subscribe();
            // Placement configures inactive objects before moving them into the scene.
            if (!settings.isActiveAndEnabled) settings.Refresh();
            return settings;
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (subscribed || campaign == null || !isActiveAndEnabled) return;
            subscribed = true;
            campaign.Register(kind);
            campaign.Changed += Refresh;
            Refresh();
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            campaign.Changed -= Refresh;
            campaign.Unregister(kind);
        }

        private void Refresh()
        {
            if (campaign != null && !fixture) apply(campaign);
        }

        internal void ApplyProcessing(UpgradeId speed, ref float elapsed, UpgradeId? storage = null)
        {
            float updated = campaign.Value(speed);
            if (updated != Duration)
            {
                elapsed *= updated / Duration;
                duration = updated;
            }
            SpeedLevel = campaign.Level(speed);
            if (!storage.HasValue) return;
            capacity = Mathf.RoundToInt(campaign.Value(storage.Value));
            CapacityLevel = campaign.Level(storage.Value);
        }

        // Legacy accelerated fixtures explicitly supply timings, never purchases.
        public void Configure(float[] processingDurations, int[] bufferCapacities, int[] processingPrices, int[] bufferPrices)
        {
            fixture = true;
            duration = processingDurations?.Length > 0 ? Mathf.Max(.05f, processingDurations[0]) : 3f;
            capacity = bufferCapacities?.Length > 0 ? Mathf.Max(1, bufferCapacities[0]) : 5;
        }
    }
}
