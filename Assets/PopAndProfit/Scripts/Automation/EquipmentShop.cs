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
        private TestScenarios testScenarios;
        private readonly Dictionary<EquipmentDefinition, int> pending = new Dictionary<EquipmentDefinition, int>();
        public IReadOnlyList<EquipmentDefinition> Definitions => definitions;
        public string Feedback { get; private set; } = "Придбайте обладнання й натисніть B для розміщення.";
        public event Action OnChanged;

        private void Awake() => testScenarios = FindAnyObjectByType<TestScenarios>();

        public int GetPendingCount(EquipmentDefinition definition) => definition != null && pending.TryGetValue(definition, out int count) ? count : 0;
        public bool IsUnlocked(EquipmentDefinition definition) => definition != null && (definition.Kind == EquipmentKind.AutoSupplier
            ? testScenarios != null || economy != null && economy.Rules.V3 && economy.Statistics.AutomaticallyOpenedBottles >= 500
            : testScenarios != null || milestones == null || milestones.IsUnlocked(definition.Kind));
        public string GetUnlockDescription(EquipmentDefinition definition) => definition == null ? "Недоступно" :
            testScenarios != null ? "Відкрито в тестовій сцені" : definition.Kind == EquipmentKind.AutoSupplier ? (IsUnlocked(definition) ? "Відкрито" : $"Відкрито автоматично: {economy.Statistics.AutomaticallyOpenedBottles}/500") : milestones == null ? "Відкрито" : milestones.GetUnlockDescription(definition.Kind);
        public bool Buy(EquipmentDefinition definition)
        {
            if (!IsListed(definition) || definition.Prefab == null || placement == null)
            {
                Feedback = "Обладнання недоступне.";
                return false;
            }
            if (!IsUnlocked(definition))
            {
                Feedback = GetUnlockDescription(definition);
                return false;
            }
            if (economy == null || economy.Wallet == null || !economy.Wallet.TrySpend(definition.Price))
            {
                Feedback = "Бракує коштів на " + definition.DisplayName + ".";
                return false;
            }
            pending[definition] = GetPendingCount(definition) + 1;
            economy.Statistics.RecordEquipmentPurchase(definition.Price);
            Feedback = definition.DisplayName + " · придбано. Натисніть B для розміщення.";
            OnChanged?.Invoke();
            return true;
        }
        public bool ResumePlacement(EquipmentDefinition definition)
        {
            if (GetPendingCount(definition) <= 0 || placement == null)
            {
                Feedback = "Придбайте обладнання в терміналі.";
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
            Feedback = "Придбайте конвеєр у терміналі.";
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
        internal EquipmentDefinition FindDefinition(string id) =>
            Array.Find(definitions, definition => definition != null && definition.DefinitionId == id);

        internal EquipmentPurchase[] CapturePurchases()
        {
            var purchases = new List<EquipmentPurchase>();
            foreach (EquipmentDefinition definition in definitions)
            {
                int count = GetPendingCount(definition);
                if (count > 0) purchases.Add(new EquipmentPurchase { definition = definition.DefinitionId, count = count });
            }
            return purchases.ToArray();
        }

        internal void RestorePurchases(EquipmentPurchase[] purchases)
        {
            pending.Clear();
            foreach (var purchase in purchases) pending.Add(FindDefinition(purchase.definition), purchase.count);
            OnChanged?.Invoke();
        }

        private bool IsListed(EquipmentDefinition definition) => definition != null && Array.IndexOf(definitions, definition) >= 0;
    }
}
