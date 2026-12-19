using System;
using System.Collections.Generic;

namespace PopAndProfit
{
    [Serializable]
    public sealed class FactoryProgress
    {
        [Serializable]
        public struct Entry
        {
            public UpgradeId id;
            public int level;
        }

        public int version = 1;
        public Entry[] tracks;
        public ContainerType[] contracts;
    }

    // One instance per economy. Configuration is shared, purchased levels are session state.
    public sealed class GlobalUpgrades
    {
        private readonly GameEconomy economy;
        private readonly Dictionary<UpgradeId, UpgradeDefinition> definitions = new();
        private readonly Dictionary<UpgradeId, int> levels = new();
        private readonly Dictionary<EquipmentKind, int> installed = new();
        public IReadOnlyList<UpgradeDefinition> Definitions => economy.Rules.FactoryUpgrades;
        public event Action Changed;

        internal GlobalUpgrades(GameEconomy owner)
        {
            economy = owner;
            foreach (var track in Definitions)
            {
                definitions.Add(track.Id, track);
                levels.Add(track.Id, track.IsModule && !owner.Rules.V3 ? 1 : track.Start);
            }
        }

        public void Register(EquipmentKind kind) => installed[kind] = Count(kind) + 1;
        public void Unregister(EquipmentKind kind) => installed[kind] = Math.Max(0, Count(kind) - 1);
        public int Count(EquipmentKind kind) => installed.TryGetValue(kind, out int count) ? count : 0;
        public int Level(UpgradeId id) => levels[id];
        public float Value(UpgradeId id) => definitions[id].ValueAt(Level(id));
        public float NextValue(UpgradeId id) => definitions[id].ValueAt(Math.Min(Level(id) + 1, definitions[id].MaxLevel));
        public int Price(UpgradeId id) => definitions[id].PriceAt(Level(id));

        public bool Supports(ContainerType type) => type switch
        {
            ContainerType.Bottle => true,
            ContainerType.TinCan => Level(UpgradeId.Aluminum) == 1,
            ContainerType.Glass => Level(UpgradeId.Glass) == 1,
            _ => false
        };

        public string LockedReason(UpgradeId id)
        {
            if (!definitions.TryGetValue(id, out var track)) return "Невідоме покращення";
            if (Level(id) >= track.MaxLevel) return track.IsModule ? "Активний" : "Максимум";
            if (id == UpgradeId.Aluminum && !economy.IsUnlocked(ContainerType.TinCan)) return "Потрібен контракт на банки";
            if (id == UpgradeId.Glass && !economy.IsUnlocked(ContainerType.Glass)) return "Потрібен контракт на скло";
            if (Price(id) <= 0) return "Ціна недоступна";
            if (economy.Wallet == null || economy.Wallet.Balance < Price(id)) return "Недостатньо коштів";
            return null;
        }

        // Reject a repeated UI command for a level that has already changed.
        public bool TryBuy(UpgradeId id, int expectedLevel)
        {
            if (!levels.TryGetValue(id, out int level) || level != expectedLevel || LockedReason(id) != null) return false;
            int price = Price(id);
            if (!economy.Wallet.TrySpend(price)) return false;
            economy.Statistics.RecordUpgradePurchase(price);
            levels[id] = level + 1;
            Changed?.Invoke();
            return true;
        }

        internal bool CanRestore(FactoryProgress state)
        {
            if (state == null || state.version != 1 || state.tracks == null || state.tracks.Length != levels.Count || state.contracts == null) return false;
            var tracks = new HashSet<UpgradeId>();
            foreach (var track in state.tracks)
                if (!definitions.TryGetValue(track.id, out var config) || !tracks.Add(track.id) ||
                    track.level < config.Start || track.level > config.MaxLevel) return false;
            return Array.TrueForAll(state.contracts, type => Enum.IsDefined(typeof(ContainerType), type));
        }

        internal void Restore(FactoryProgress state)
        {
            foreach (var track in state.tracks) levels[track.id] = track.level;
            Changed?.Invoke();
        }

        public FactoryProgress Capture()
        {
            var snapshot = new FactoryProgress { tracks = new FactoryProgress.Entry[Definitions.Count] };
            for (int i = 0; i < Definitions.Count; i++)
            {
                var id = Definitions[i].Id;
                snapshot.tracks[i] = new FactoryProgress.Entry { id = id, level = Level(id) };
            }
            var contracts = new List<ContainerType>();
            foreach (ContainerType type in Enum.GetValues(typeof(ContainerType)))
                if (economy.IsUnlocked(type)) contracts.Add(type);
            snapshot.contracts = contracts.ToArray();
            return snapshot;
        }
    }
}
