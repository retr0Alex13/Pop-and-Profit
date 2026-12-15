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
        private readonly Queue<IncomeEntry> recentIncome = new Queue<IncomeEntry>();
        private decimal incomeInWindow;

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
            CountRecent(recentOpenings);
            OnBottleOpened?.Invoke(automatic);
            OnChanged?.Invoke();
        }

        public void RecordRecycling()
        {
            RecycledBottles++;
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
