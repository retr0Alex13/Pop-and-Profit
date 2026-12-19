using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace PopAndProfit
{
    public sealed class GameStatistics
    {
        private const double PRODUCTION_WINDOW_SECONDS = 60d;
        private readonly Func<double> currentTime;
        private readonly Queue<double> recentOpenings = new Queue<double>();
        private readonly Queue<double> recentSubmissions = new Queue<double>();
        private readonly Queue<double> recentRecycling = new Queue<double>();
        private readonly Queue<IncomeEntry> recentIncome = new Queue<IncomeEntry>();
        private decimal incomeInWindow;
        private readonly Queue<IncomeEntry> codes = new Queue<IncomeEntry>();
        private readonly Queue<IncomeEntry> refunds = new Queue<IncomeEntry>();
        private readonly Queue<IncomeEntry> supplies = new Queue<IncomeEntry>();
        private readonly Queue<IncomeEntry> milestones = new Queue<IncomeEntry>();
        private readonly Queue<IncomeEntry> equipment = new Queue<IncomeEntry>();
        private readonly Queue<IncomeEntry> upgrades = new Queue<IncomeEntry>();
        public decimal CodeIncomePerMinute => SumRecent(codes);
        public decimal RefundsPerMinute => SumRecent(refunds);
        public decimal SupplyCostPerMinute => SumRecent(supplies);
        public decimal MilestoneRewardsPerMinute => SumRecent(milestones);
        public decimal EquipmentCostPerMinute => SumRecent(equipment);
        public decimal UpgradeCostPerMinute => SumRecent(upgrades);
        public int RecycledPerMinute => CountRecent(recentRecycling);
        public decimal OperatingCashFlow => CodeIncomePerMinute + RefundsPerMinute - SupplyCostPerMinute;

        public void RecordSupply(decimal amount)
        {
            TotalSupplySpent += amount;
            Track(supplies, amount);
        }
        public void RecordRefund(decimal amount)
        {
            TotalRecyclingRefunds += amount;
            Track(refunds, amount);
        }
        internal void RecordMilestoneReward(decimal amount) => Track(milestones, amount);
        internal void RecordEquipmentPurchase(decimal amount) => Track(equipment, amount);
        internal void RecordUpgradePurchase(decimal amount) => Track(upgrades, amount);

        private void Track(Queue<IncomeEntry> entries, decimal amount)
        {
            entries.Enqueue(new IncomeEntry(currentTime(), amount));
            Trim(entries);
        }
        private void Trim(Queue<IncomeEntry> entries)
        {
            double cutoff = currentTime() - PRODUCTION_WINDOW_SECONDS;
            while (entries.Count > 0 && entries.Peek().Time <= cutoff) entries.Dequeue();
        }
        private decimal SumRecent(Queue<IncomeEntry> entries)
        {
            Trim(entries);
            decimal total = 0m;
            foreach (var entry in entries) total += entry.Amount;
            return total;
        }

        private readonly struct IncomeEntry
        {
            public double Time { get; }
            public decimal Amount { get; }
            public IncomeEntry(double time, decimal amount)
            {
                Time = time;
                Amount = amount;
            }
        }

        public event Action OnChanged;
        public event Action<bool> OnBottleOpened;
        public event Action<RedemptionResult> OnCodeSubmitted;
        public event Action OnBottleRecycled;
        public event Action<decimal> OnMoneyEarned;
        public int OpenedBottles { get; private set; }
        public int AutomaticallyOpenedBottles { get; private set; }
        public int SubmittedCodes { get; private set; }
        public int WinningCodes { get; private set; }
        public int RecycledBottles { get; private set; }
        public decimal TotalCodeWinnings { get; private set; }
        public int BiggestReward { get; private set; }
        public decimal TotalMoneyEarned { get; private set; }
        public int BottlesOpenedPerMinute => CountRecent(recentOpenings);
        public int CodesScannedPerMinute => CountRecent(recentSubmissions);
        public decimal MoneyEarnedPerMinute
        {
            get
            {
                TrimRecentIncome();
                return incomeInWindow;
            }
        }

        public decimal TotalSupplySpent { get; private set; }
        public decimal TotalRecyclingRefunds { get; private set; }
        public int PeakOpeningsPerMinute { get; private set; }

        internal StatisticsSnapshot CaptureState() => new StatisticsSnapshot
        {
            opened = OpenedBottles,
            automatic = AutomaticallyOpenedBottles,
            submitted = SubmittedCodes,
            winning = WinningCodes,
            recycled = RecycledBottles,
            biggest = BiggestReward,
            peak = PeakOpeningsPerMinute,
            winnings = SaveMoney.Write(TotalCodeWinnings),
            income = SaveMoney.Write(TotalMoneyEarned),
            refunds = SaveMoney.Write(TotalRecyclingRefunds),
            supplies = SaveMoney.Write(TotalSupplySpent)
        };

        internal void RestoreState(StatisticsSnapshot state)
        {
            OpenedBottles = state.opened;
            AutomaticallyOpenedBottles = state.automatic;
            SubmittedCodes = state.submitted;
            WinningCodes = state.winning;
            RecycledBottles = state.recycled;
            BiggestReward = state.biggest;
            PeakOpeningsPerMinute = state.peak;
            TotalCodeWinnings = SaveMoney.Read(state.winnings);
            TotalMoneyEarned = SaveMoney.Read(state.income);
            TotalRecyclingRefunds = SaveMoney.Read(state.refunds);
            TotalSupplySpent = SaveMoney.Read(state.supplies);
        }

        public GameStatistics(Func<double> currentTime = null)
        {
            this.currentTime = currentTime ?? GetMonotonicTime;
        }

        public void RecordOpening()
        {
            RecordOpening(false);
        }

        public void RecordOpening(bool automatic)
        {
            OpenedBottles++;
            if (automatic)
            {
                AutomaticallyOpenedBottles++;
            }
            recentOpenings.Enqueue(currentTime());
            PeakOpeningsPerMinute = Math.Max(PeakOpeningsPerMinute, CountRecent(recentOpenings));
            OnBottleOpened?.Invoke(automatic);
            OnChanged?.Invoke();
        }

        public void RecordRecycling()
        {
            RecycledBottles++;
            recentRecycling.Enqueue(currentTime());
            CountRecent(recentRecycling);
            OnBottleRecycled?.Invoke();
            OnChanged?.Invoke();
        }

        public void RecordRedemption(RedemptionResult result)
        {
            if (!result.Accepted)
            {
                return;
            }
            SubmittedCodes++;
            recentSubmissions.Enqueue(currentTime());
            CountRecent(recentSubmissions);
            if (result.Reward > 0)
            {
                Track(codes, result.Reward);
                TotalCodeWinnings += result.Reward;
                WinningCodes++;
                BiggestReward = Math.Max(BiggestReward, result.Reward);
            }
            OnCodeSubmitted?.Invoke(result);
            OnChanged?.Invoke();
        }

        public void RecordIncome(decimal amount)
        {
            if (amount <= 0m)
            {
                return;
            }
            TotalMoneyEarned += amount;
            recentIncome.Enqueue(new IncomeEntry(currentTime(), amount));
            incomeInWindow += amount;
            TrimRecentIncome();
            OnMoneyEarned?.Invoke(amount);
            OnChanged?.Invoke();
        }

        public void RecordTestSubmissions(int count)
        {
            if (count <= 0) { return; }
            SubmittedCodes += count;
            OnChanged?.Invoke();
        }

        private int CountRecent(Queue<double> times)
        {
            double cutoff = currentTime() - PRODUCTION_WINDOW_SECONDS;
            while (times.Count > 0 && times.Peek() <= cutoff)
            {
                times.Dequeue();
            }
            return times.Count;
        }

        private void TrimRecentIncome()
        {
            double cutoff = currentTime() - PRODUCTION_WINDOW_SECONDS;
            while (recentIncome.Count > 0 && recentIncome.Peek().Time <= cutoff)
            {
                incomeInWindow -= recentIncome.Dequeue().Amount;
            }
        }

        private static double GetMonotonicTime()
        {
            return (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        }
    }
}
