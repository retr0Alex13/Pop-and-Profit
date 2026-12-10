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
        }
    }
}

