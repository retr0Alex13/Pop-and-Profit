using System;
using System.Collections.Generic;

namespace PopAndProfit
{
    public enum RedemptionStatus
    {
        Invalid, Unopened, Duplicate, Losing, Winning
    }
    public readonly struct RedemptionResult
    {
        public RedemptionStatus Status
        {
            get;
        }
        public int Reward
        {
            get;
        }
        public bool Accepted => Status == RedemptionStatus.Losing || Status == RedemptionStatus.Winning;
        public RedemptionResult(RedemptionStatus status, int reward = 0)
        {
            Status = status;
            Reward = reward;
        }
    }
    public sealed class CodeLedger
    {
        private sealed class Entry
        {
            public int Reward
            {
                get;
            }
            public bool IsOpened
            {
                get; set;
            }
            public bool IsSubmitted
            {
                get; set;
            }
            public Entry(int reward)
            {
                Reward = reward;
            }
        }
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly Random random = new Random();
        private readonly GameRules rules;
        public CodeLedger(GameRules rules)
        {
            this.rules = rules;
        }
        public string RegisterBottle()
        {
            string code;
            do
            {
                code = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            } while (entries.ContainsKey(code));
            entries.Add(code, new Entry(rules.RollReward(random.NextDouble())));
            return code;
        }
        public bool Reveal(string code)
        {
            if (!entries.TryGetValue(code, out Entry entry) || entry.IsOpened)
            {
                return false;
            }
            entry.IsOpened = true;
            return true;
        }
        public RedemptionResult Redeem(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || !entries.TryGetValue(code.Trim(), out Entry entry))
            {
                return new RedemptionResult(RedemptionStatus.Invalid);
            }
            if (!entry.IsOpened)
            {
                return new RedemptionResult(RedemptionStatus.Unopened);
            }
            if (entry.IsSubmitted)
            {
                return new RedemptionResult(RedemptionStatus.Duplicate);
            }
            entry.IsSubmitted = true;
            return new RedemptionResult(entry.Reward > 0 ? RedemptionStatus.Winning : RedemptionStatus.Losing, entry.Reward);
        }
    }
}
