using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaHudGraphic;
using static PopAndProfit.SodaUI;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private TMP_Text campaignPrizeStatus, campaignOpenings, campaignChecked, campaignBiggest, campaignTotal, campaignRecoveryStatus;
        private RectTransform campaignProgress;
        private Button campaignRecover;

        private void CreateCampaignPage()
        {
            var page = pages[CampaignPage];
            var prize = Surface(page, "Головний приз", 0, 154, 894, 160, Card);
            Left(prize, "ГОЛОВНИЙ ПРИЗ LUCKY POP", -155, 47, 544, 14, Amber);
            Left(prize, Money.Format(CodeLedger.GrandPrize), -155, 5, 544, 36, Color.white, 48);
            campaignPrizeStatus = Left(prize, "", -155, -46, 544, 16, Mint);
            Icon(prize, TerminalArt.Design.Bolt, 330, 72).color = Amber;

            var progress = Surface(page, "Акційна тара", 0, 14, 894, 104, Card);
            campaignOpenings = Left(progress, "", 0, 27, 846, 17, Color.white);
            campaignProgress = ProgressBar(progress, 0, -28, 846);

            campaignChecked = CreateCampaignMetric(page, -302, "Унікальні коди перевірено");
            campaignBiggest = CreateCampaignMetric(page, 0, "Найбільший виграш");
            campaignTotal = CreateCampaignMetric(page, 302, "Усі виграші");

            var recovery = Surface(page, "Втрачені коди", 0, -174, 894, 104, Card);
            Left(recovery, "Втрачені коди", -130, 21, 586, 17, Color.white);
            campaignRecoveryStatus = Left(recovery, "Перевіряйте коди з відкритої тари, якщо кришку або язичок втрачено.", -130, -15, 586, 14, Muted, 44);
            campaignRecover = Action(recovery, "Перевірити", 333, 0, 170, 40, RecoverCampaignCode, Mint);
        }

        private static TMP_Text CreateCampaignMetric(RectTransform page, float x, string label)
        {
            var card = Surface(page, label, x, -75, 290, 64, Card);
            Left(card, label, 0, 15, 258, 13, Muted);
            return Left(card, "", 0, -12, 258, 20, Color.white);
        }

        private void RefreshCampaignPage()
        {
            var ledger = economy.Stock.Ledger;
            int target = ledger.PromotionOpeningTarget;
            int openings = Mathf.Min(ledger.PromotionalOpenings, target);
            campaignPrizeStatus.text = ledger.JackpotClaimed ? "ПРИЗ ОТРИМАНО · ВИРОБНИЦТВО ТРИВАЄ" : "ПРИЗ ЩЕ НЕ ОТРИМАНО";
            campaignPrizeStatus.color = ledger.JackpotClaimed ? Mint : Amber;
            campaignOpenings.text = $"Відкрито акційної тари · {openings:N0} / {target:N0}";
            FillProgress(campaignProgress, target > 0 ? (float)openings / target : 0f, ledger.JackpotClaimed);
            campaignChecked.text = ledger.UniqueCodesChecked.ToString("N0");
            campaignBiggest.text = Money.Format(ledger.BiggestReward);
            campaignTotal.text = Money.Format(ledger.TotalWinnings);
            campaignRecover.interactable = ledger.TryGetRecoverableCode(out _);
        }

        private void RecoverCampaignCode()
        {
            if (!economy.Stock.Ledger.TryGetRecoverableCode(out string code)) return;
            var result = terminal.CheckCode(code);
            campaignRecoveryStatus.text = result.Accepted
                ? code + " · " + TerminalScreen.RewardMessage(result)
                : "Код уже перевірено або його неможливо відновити.";
            campaignRecoveryStatus.color = result.Accepted && result.Reward >= 100 ? Amber : Muted;
            RefreshCampaignPage();
        }
    }
}
