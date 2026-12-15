using System;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class ObjectiveTracker : MonoBehaviour
    {
        private enum ObjectiveType { Milestone, EquipmentUnlock, EquipmentAffordability, Complete }
        private static readonly EquipmentKind[] EQUIPMENT_ORDER =
        {
            EquipmentKind.Opener, EquipmentKind.Recycler, EquipmentKind.Hopper, EquipmentKind.Scanner
        };
        [SerializeField] private MilestoneManager milestones;
        [SerializeField] private EquipmentDefinition[] equipment;
        private int equipmentIndex;
        private bool firstMilestoneComplete;
        private ObjectiveType currentType;
        private MilestoneDefinition currentMilestone;
        private EquipmentDefinition currentEquipment;
        public event Action OnObjectiveChanged;
        public string Title { get; private set; } = "Preparing your first task…";
        public string Detail { get; private set; } = string.Empty;
        public decimal Progress { get; private set; }
        public decimal Target { get; private set; } = 1m;
        public bool IsComplete => currentType == ObjectiveType.Complete;

        private void OnEnable()
        {
            if (milestones != null) { milestones.OnChanged += Refresh; }
            if (milestones != null && milestones.Statistics != null) { milestones.Statistics.OnChanged += Refresh; }
            if (milestones != null && milestones.Economy != null && milestones.Economy.Wallet != null) { milestones.Economy.Wallet.OnMoneyEarned += OnMoneyEarned; }
        }

        private void Start() { Refresh(); }

        private void OnDisable()
        {
            if (milestones != null) { milestones.OnChanged -= Refresh; }
            if (milestones != null && milestones.Statistics != null) { milestones.Statistics.OnChanged -= Refresh; }
            if (milestones != null && milestones.Economy != null && milestones.Economy.Wallet != null) { milestones.Economy.Wallet.OnMoneyEarned -= OnMoneyEarned; }
        }

        public void Refresh()
        {
            if (milestones == null || milestones.Economy == null) { SetObjective("Tasks unavailable", "Connect progression and economy references.", 0m, 1m, ObjectiveType.Complete); return; }
            if (!firstMilestoneComplete)
            {
                foreach (MilestoneDefinition milestone in milestones.Milestones)
                {
                    if (milestone == null) { continue; }
                    if (milestone.IsCompleted) { firstMilestoneComplete = true; break; }
                    currentMilestone = milestone;
                    decimal progress = milestones.GetProgress(milestone);
                    SetObjective(milestone.Name, milestone.Description + " Reward: " + Money.Format(milestone.Reward) + ".", progress, milestone.Target, ObjectiveType.Milestone);
                    return;
                }
                firstMilestoneComplete = true;
            }
            currentMilestone = null;
            while (equipmentIndex < EQUIPMENT_ORDER.Length)
            {
                EquipmentKind kind = EQUIPMENT_ORDER[equipmentIndex];
                if (milestones.IsUnlocked(kind))
                {
                    EquipmentDefinition definition = FindEquipment(kind);
                    if (definition == null) { equipmentIndex++; continue; }
                    currentEquipment = definition;
                    if (milestones.Economy.Wallet.Balance >= definition.Price)
                    {
                        equipmentIndex++;
                        continue;
                    }
                    else
                    {
                        SetObjective("Save for " + definition.DisplayName, "Earn " + Money.Format(definition.Price) + " for this purchase. Current balance: " + Money.Format(milestones.Economy.Wallet.Balance) + ".", milestones.Economy.Wallet.Balance, definition.Price, ObjectiveType.EquipmentAffordability);
                    }
                    return;
                }
                decimal progress;
                int target;
                milestones.TryGetEquipmentUnlockProgress(kind, out progress, out target);
                currentEquipment = FindEquipment(kind);
                if (currentEquipment == null) { equipmentIndex++; continue; }
                SetObjective("Unlock " + currentEquipment.DisplayName, milestones.GetUnlockDescription(kind) + ".", progress, Math.Max(1, target), ObjectiveType.EquipmentUnlock);
                return;
            }
            for (int milestoneIndex = 1; milestoneIndex < milestones.Milestones.Count; milestoneIndex++)
            {
                MilestoneDefinition milestone = milestones.Milestones[milestoneIndex];
                if (milestone == null || milestone.IsCompleted) { continue; }
                currentMilestone = milestone;
                SetObjective(milestone.Name, milestone.Description + " Reward: " + Money.Format(milestone.Reward) + ".", milestones.GetProgress(milestone), milestone.Target, ObjectiveType.Milestone);
                return;
            }
            SetObjective("All tasks complete", "You have reached every configured milestone and equipment goal.", 1m, 1m, ObjectiveType.Complete);
        }

        public void CompleteCurrentObjective()
        {
            if (milestones == null || milestones.Economy == null || IsComplete) { return; }
            ObjectiveType completedType = currentType;
            switch (completedType)
            {
                case ObjectiveType.Milestone:
                    CompleteMilestoneProgress(currentMilestone);
                    milestones.EvaluateMilestones();
                    break;
                case ObjectiveType.EquipmentUnlock:
                    CompleteEquipmentUnlockProgress(currentEquipment.Kind);
                    milestones.EvaluateMilestones();
                    break;
                case ObjectiveType.EquipmentAffordability:
                    decimal shortfall = currentEquipment.Price - milestones.Economy.Wallet.Balance;
                    if (shortfall > 0m) { milestones.Economy.Wallet.Credit(shortfall); }
                    break;
            }
            Refresh();
        }

        private void CompleteMilestoneProgress(MilestoneDefinition milestone)
        {
            if (milestone == null) { return; }
            decimal needed = milestone.Target - milestones.GetProgress(milestone);
            if (needed <= 0m) { return; }
            switch (milestone.Metric)
            {
                case MilestoneMetric.OpenedBottles: for (int i = 0; i < needed; i++) { milestones.Statistics.RecordOpening(); } break;
                case MilestoneMetric.RecycledBottles: for (int i = 0; i < needed; i++) { milestones.Statistics.RecordRecycling(); } break;
                case MilestoneMetric.AutomaticallyOpenedBottles: for (int i = 0; i < needed; i++) { milestones.Statistics.RecordOpening(true); } break;
                case MilestoneMetric.SubmittedCodes: milestones.Statistics.RecordTestSubmissions((int)needed); break;
                case MilestoneMetric.BottlesOpenedPerMinute: for (int i = 0; i < needed; i++) { milestones.Statistics.RecordOpening(); } break;
                case MilestoneMetric.TotalMoneyEarned: milestones.Economy.Wallet.Credit(needed); break;
            }
        }

        private void CompleteEquipmentUnlockProgress(EquipmentKind kind)
        {
            decimal progress;
            int target;
            milestones.TryGetEquipmentUnlockProgress(kind, out progress, out target);
            int needed = Math.Max(0, target - (int)progress);
            if (kind == EquipmentKind.Opener || kind == EquipmentKind.Scanner) { milestones.Statistics.RecordTestSubmissions(needed); }
            if (kind == EquipmentKind.Hopper) { for (int i = 0; i < needed; i++) { milestones.Statistics.RecordOpening(true); } }
            if (kind == EquipmentKind.Recycler) { for (int i = 0; i < needed; i++) { milestones.Statistics.RecordRecycling(); } }
        }

        private EquipmentDefinition FindEquipment(EquipmentKind kind)
        {
            if (equipment == null) { return null; }
            foreach (EquipmentDefinition definition in equipment) { if (definition != null && definition.Kind == kind) { return definition; } }
            return null;
        }

        private void OnMoneyEarned(decimal amount) { Refresh(); }

        private void SetObjective(string title, string detail, decimal progress, decimal target, ObjectiveType type)
        {
            bool changed = Title != title || Detail != detail || Progress != Math.Min(progress, target) || Target != Math.Max(1m, target) || currentType != type;
            Title = title; Detail = detail; Progress = Math.Min(progress, target); Target = Math.Max(1m, target); currentType = type;
            if (changed) { OnObjectiveChanged?.Invoke(); }
        }
    }
}
