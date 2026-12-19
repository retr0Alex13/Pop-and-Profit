using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class StatisticsPanel : MonoBehaviour
    {
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TMP_Text statisticsText;
        private void LateUpdate()
        {
            GameStatistics statistics = economy.Statistics;
            statisticsText.text = $"Opened: {statistics.OpenedBottles}     Submitted: {statistics.SubmittedCodes}     Winning: {statistics.WinningCodes}\n" +
                $"Total earned: {Money.Format(economy.Wallet.TotalEarned)}     Recycled: {statistics.RecycledBottles}     Biggest reward: {Money.Format(statistics.BiggestReward)}";
            if (economy.Rules.V3)
                statisticsText.text += $"\n60s   Codes {Money.Format(statistics.CodeIncomePerMinute)}   Refunds {Money.Format(statistics.RefundsPerMinute)}   Supply {Money.Format(statistics.SupplyCostPerMinute)}   Net {Money.Format(statistics.OperatingCashFlow)}";
        }
    }
}

