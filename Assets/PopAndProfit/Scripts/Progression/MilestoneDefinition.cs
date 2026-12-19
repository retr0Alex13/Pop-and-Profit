using System;
using UnityEngine;

namespace PopAndProfit
{
    public enum MilestoneMetric
    {
        OpenedBottles, RecycledBottles, AutomaticallyOpenedBottles,
        SubmittedCodes, BottlesOpenedPerMinute, TotalMoneyEarned
    }

    [Serializable]
    public sealed class MilestoneDefinition
    {
        [SerializeField] private string identifier;
        [SerializeField] private string name;
        [SerializeField, TextArea] private string description;
        [SerializeField] private MilestoneMetric metric;
        [SerializeField, Min(1)] private int target = 1;
        [SerializeField, Min(0)] private int reward;
        public string Identifier => identifier;
        public string Name => name;
        public string Description => description;
        public MilestoneMetric Metric => metric;
        public int Target => Mathf.Max(1, target);
        public decimal Reward => Mathf.Max(0, reward);
        public bool IsCompleted { get; private set; }

        public MilestoneDefinition(string identifier, string name, string description, MilestoneMetric metric, int target, int reward)
        {
            this.identifier = identifier;
            this.name = name;
            this.description = description;
            this.metric = metric;
            this.target = target;
            this.reward = reward;
        }

        internal void Complete()
        {
            RestoreCompletion(true);
        }

        internal void RestoreCompletion(bool completed) => IsCompleted = completed;
    }
}
