using System;
using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class EquipmentShop : MonoBehaviour
    {
        [SerializeField] private GameEconomy economy;
        [SerializeField] private MilestoneManager milestones;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private EquipmentDefinition[] definitions = Array.Empty<EquipmentDefinition>();
        private readonly Dictionary<EquipmentDefinition, int> pending = new Dictionary<EquipmentDefinition, int>();
        public IReadOnlyList<EquipmentDefinition> Definitions => definitions;
        public string Feedback { get; private set; } = "Buy one item, then press B to build.";
        public event Action OnChanged;
        public int GetPendingCount(EquipmentDefinition definition) => definition != null && pending.TryGetValue(definition, out int count) ? count : 0;
        public bool IsUnlocked(EquipmentDefinition definition) => definition != null && (milestones == null || milestones.IsUnlocked(definition.Kind));
        public string GetUnlockDescription(EquipmentDefinition definition) => definition == null ? "Unavailable" : milestones == null ? "Unlocked" : milestones.GetUnlockDescription(definition.Kind);
        public bool Buy(EquipmentDefinition definition)
        {
            if (!IsListed(definition) || definition.Prefab == null || placement == null)
            {
                Feedback = "Equipment is unavailable.";
                return false;
            }
            if (!IsUnlocked(definition))
            {
                Feedback = GetUnlockDescription(definition);
                return false;
            }
            if (economy == null || economy.Wallet == null || !economy.Wallet.TrySpend(definition.Price))
            {
                Feedback = "Not enough money for " + definition.DisplayName + ".";
                return false;
            }
            pending[definition] = GetPendingCount(definition) + 1;
            Feedback = definition.DisplayName + " purchased. Press B to open your build inventory.";
            OnChanged?.Invoke();
            return true;
        }
        public bool ResumePlacement(EquipmentDefinition definition)
        {
            if (GetPendingCount(definition) <= 0 || placement == null)
            {
                Feedback = "Buy equipment in the terminal Automation shop first.";
                return false;
            }
            return placement.BeginPlacement(definition, this);
        }
        public bool ResumePlacement(EquipmentKind kind)
        {
            foreach (EquipmentDefinition definition in definitions)
            {
                if (definition != null && definition.Kind == kind && GetPendingCount(definition) > 0) { return ResumePlacement(definition); }
            }
            Feedback = "Buy conveyors in the terminal Automation shop first.";
            return false;
        }
        internal void SupplyTestKit()
        {
            foreach (var item in definitions)
                pending[item] = Mathf.Max(GetPendingCount(item), item.Kind == EquipmentKind.Conveyor ? 20 : 3);
            OnChanged?.Invoke();
        }
        internal bool ConsumePending(EquipmentDefinition definition)
        {
            int count = GetPendingCount(definition);
            if (count <= 0) { return false; }
            pending[definition] = count - 1;
            OnChanged?.Invoke();
            return true;
        }
        private bool IsListed(EquipmentDefinition definition) => definition != null && Array.IndexOf(definitions, definition) >= 0;
    }
}
