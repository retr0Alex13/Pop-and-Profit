namespace PopAndProfit
{
    public sealed class GameStatistics
    {
        public int OpenedBottles
        {
            get; private set;
        }
        public int SubmittedCodes
        {
            get; private set;
        }
        public int WinningCodes
        {
            get; private set;
        }
        public int RecycledBottles
        {
            get; private set;
        }
        public int BiggestReward
        {
            get; private set;
        }
        public void RecordOpening()
        {
            OpenedBottles++;
        }
        public void RecordRecycling()
        {
            RecycledBottles++;
        }
        public void RecordRedemption(RedemptionResult result)
        {
            if (!result.Accepted)
            {
                return;
            }
            SubmittedCodes++;
            if (result.Reward <= 0)
            {
                return;
            }
            WinningCodes++;
            BiggestReward = System.Math.Max(BiggestReward, result.Reward);
        }
    }
}
