using System;
using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class MilestoneManager : MonoBehaviour
    {
        [SerializeField] private GameEconomy economy;
        [SerializeField] private MilestoneDefinition[] milestones =
        {
            new MilestoneDefinition("getting-started", "Getting Started", "Open 10 containers.", MilestoneMetric.OpenedBottles, 10, 10),
            new MilestoneDefinition("first-business", "First Business", "Recycle 100 containers.", MilestoneMetric.RecycledBottles, 100, 50),
            new MilestoneDefinition("going-automatic", "Going Automatic", "Automatically open 100 containers.", MilestoneMetric.AutomaticallyOpenedBottles, 100, 150),
            new MilestoneDefinition("code-hunter", "Code Hunter", "Submit 250 codes, manually or automatically.", MilestoneMetric.SubmittedCodes, 250, 250),
            new MilestoneDefinition("production-master", "Production Master", "Open 100 containers within 60 seconds.", MilestoneMetric.BottlesOpenedPerMinute, 100, 1000)
        };
        [SerializeField, Min(0)] private int openerRequiredSubmissions = 100;
        [SerializeField, Min(0)] private int scannerRequiredSubmissions = 250;
        [SerializeField, Min(0)] private int hopperRequiredAutomaticOpenings = 50;
        [SerializeField, Min(0)] private int recyclerRequiredRecycling = 100;
        private readonly HashSet<string> rewardedIdentifiers = new HashSet<string>(StringComparer.Ordinal);
        private bool evaluating;
        private bool evaluationRequested;
        public event Action OnChanged;
        public event Action<MilestoneDefinition> OnMilestoneCompleted;
        public IReadOnlyList<MilestoneDefinition> Milestones => milestones;
        public GameStatistics Statistics => economy == null ? null : economy.Statistics;
        public GameEconomy Economy => economy;

        public bool TryGetEquipmentUnlockProgress(EquipmentKind kind, out decimal progress, out int target)
        {
            progress = 0m;
            target = 0;
            if (economy == null) { return false; }
            GameStatistics statistics = economy.Statistics;
            switch (kind)
            {
                case EquipmentKind.Opener: target = Mathf.Max(0, openerRequiredSubmissions); progress = statistics.SubmittedCodes; break;
                case EquipmentKind.Scanner: target = Mathf.Max(0, scannerRequiredSubmissions); progress = statistics.SubmittedCodes; break;
                case EquipmentKind.Hopper: target = Mathf.Max(0, hopperRequiredAutomaticOpenings); progress = statistics.AutomaticallyOpenedBottles; break;
                case EquipmentKind.Recycler: target = Mathf.Max(0, recyclerRequiredRecycling); progress = statistics.RecycledBottles; break;
                case EquipmentKind.Conveyor: target = 0; progress = 0; break;
                default: return false;
            }
            return true;
        }

        private void OnEnable()
        {
            if (economy != null)
            {
                economy.Statistics.OnChanged += EvaluateMilestones;
            }
        }

        private void Start()
        {
            EvaluateMilestones();
        }

        private void OnDisable()
        {
            if (economy != null)
            {
                economy.Statistics.OnChanged -= EvaluateMilestones;
            }
        }

        public decimal GetProgress(MilestoneDefinition milestone)
        {
            if (economy == null || milestone == null)
            {
                return 0m;
            }
            GameStatistics statistics = economy.Statistics;
            switch (milestone.Metric)
            {
                case MilestoneMetric.OpenedBottles: return statistics.OpenedBottles;
                case MilestoneMetric.RecycledBottles: return statistics.RecycledBottles;
                case MilestoneMetric.AutomaticallyOpenedBottles: return statistics.AutomaticallyOpenedBottles;
                case MilestoneMetric.SubmittedCodes: return statistics.SubmittedCodes;
                case MilestoneMetric.BottlesOpenedPerMinute: return statistics.BottlesOpenedPerMinute;
                case MilestoneMetric.TotalMoneyEarned: return statistics.TotalMoneyEarned;
                default: return 0m;
            }
        }

        public bool IsUnlocked(EquipmentKind kind)
        {
            if (kind == EquipmentKind.Conveyor)
            {
                return true;
            }
            if (economy == null)
            {
                return false;
            }
            GameStatistics statistics = economy.Statistics;
            switch (kind)
            {
                case EquipmentKind.Opener: return statistics.SubmittedCodes >= Mathf.Max(0, openerRequiredSubmissions);
                case EquipmentKind.Scanner: return statistics.SubmittedCodes >= Mathf.Max(0, scannerRequiredSubmissions);
                case EquipmentKind.Hopper: return statistics.AutomaticallyOpenedBottles >= Mathf.Max(0, hopperRequiredAutomaticOpenings);
                case EquipmentKind.Recycler: return statistics.RecycledBottles >= Mathf.Max(0, recyclerRequiredRecycling);
                default: return false;
            }
        }

        public string GetUnlockDescription(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.Opener: return $"Submit {Mathf.Max(0, openerRequiredSubmissions)} codes";
                case EquipmentKind.Scanner: return $"Submit {Mathf.Max(0, scannerRequiredSubmissions)} codes (manual submissions count)";
                case EquipmentKind.Hopper: return $"Automatically open {Mathf.Max(0, hopperRequiredAutomaticOpenings)} containers";
                case EquipmentKind.Recycler: return $"Recycle {Mathf.Max(0, recyclerRequiredRecycling)} containers";
                case EquipmentKind.Conveyor: return "Available from the start";
                default: return "Unknown equipment";
            }
        }

        public void EvaluateMilestones()
        {
            if (economy == null || economy.Wallet == null)
            {
                return;
            }
            if (evaluating)
            {
                evaluationRequested = true;
                return;
            }
            evaluating = true;
            try
            {
                do
                {
                    evaluationRequested = false;
                    foreach (MilestoneDefinition milestone in milestones)
                    {
                        if (milestone == null || milestone.IsCompleted || string.IsNullOrWhiteSpace(milestone.Identifier) || GetProgress(milestone) < milestone.Target)
                        {
                            continue;
                        }
                        // Complete before crediting: income events can request another evaluation.
                        milestone.Complete();
                        if (rewardedIdentifiers.Add(milestone.Identifier))
                        {
                            economy.Wallet.Credit(milestone.Reward);
                            OnMilestoneCompleted?.Invoke(milestone);
                        }
                    }
                } while (evaluationRequested);
            }
            finally
            {
                evaluating = false;
            }
            OnChanged?.Invoke();
        }
    }
}
