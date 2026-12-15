using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel : MonoBehaviour
    {
        [SerializeField] private TerminalScreen terminal;
        [SerializeField] private RectTransform terminalContent;
        [SerializeField] private EquipmentShop shop;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private MilestoneManager milestones;
        [SerializeField] private HandheldScannerShop handheldScanner;
        private GameObject toolsPage;
        private Button scannerPurchaseButton;
        private TMP_Text scannerPurchaseLabel;
        private TMP_Text toolsFeedback;
        private readonly List<GameObject> manualContent = new List<GameObject>();
        private readonly List<bool> manualVisibility = new List<bool>();
        private readonly List<TMP_Text> equipmentLabels = new List<TMP_Text>();
        private readonly List<Button> purchaseButtons = new List<Button>();
        private GameObject automationPage;
        private GameObject statisticsPage;
        private GameObject progressionPage;
        private TMP_Text statisticsText;
        private TMP_Text progressionText;
        private TMP_Text feedbackText;
        private float nextRefresh;

        private void Start()
        {
            foreach (Transform child in terminalContent)
            {
                manualContent.Add(child.gameObject);
                manualVisibility.Add(child.gameObject.activeSelf);
            }
            CreateAutomationPage();
            statisticsPage = PrototypePanelLayout.Panel(terminalContent, "Production statistics", new Vector2(1120, 465)).gameObject;
            statisticsText = PrototypePanelLayout.Text(statisticsPage.transform, string.Empty, Vector2.zero, new Vector2(1040, 420), 24);
            progressionPage = PrototypePanelLayout.Panel(terminalContent, "Progression", new Vector2(1120, 465)).gameObject;
            progressionText = PrototypePanelLayout.Text(progressionPage.transform, string.Empty, Vector2.zero, new Vector2(1040, 440), 19);
            progressionText.enableAutoSizing = true;
            progressionText.fontSizeMin = 13;
            progressionText.fontSizeMax = 19;
            CreateToolsPage();
            CreateHome();
        }

        private void CreateAutomationPage()
        {
            automationPage = PrototypePanelLayout.Panel(terminalContent, "Automation shop", new Vector2(1120, 580)).gameObject;
            PrototypePanelLayout.Text(automationPage.transform, "AUTOMATION  /  Buy one item  /  Press B after closing to build", new Vector2(0, 255), new Vector2(1060, 40), 24);
            for (int i = 0; i < shop.Definitions.Count; i++)
            {
                EquipmentDefinition definition = shop.Definitions[i];
                float position = 190 - i * 64;
                equipmentLabels.Add(PrototypePanelLayout.Text(automationPage.transform, string.Empty, new Vector2(-180, position), new Vector2(690, 62), 16));
                purchaseButtons.Add(PrototypePanelLayout.Button(automationPage.transform, "Buy 1", new Vector2(330, position), new Vector2(220, 42), () => Buy(definition)));
            }
            feedbackText = PrototypePanelLayout.Text(automationPage.transform, string.Empty, new Vector2(0, -260), new Vector2(1060, 38), 18);
        }

        private void CreateToolsPage()
        {
            toolsPage = PrototypePanelLayout.Panel(terminalContent, "Tools shop", new Vector2(1120, 465)).gameObject;
            PrototypePanelLayout.Text(toolsPage.transform, "HANDHELD CODE SCANNER", new Vector2(0, 150), new Vector2(1000, 50), 28);
            PrototypePanelLayout.Text(toolsPage.transform, "Buy once to own it. Press Q to equip, then aim at a revealed cap and click to copy its code.\nPaste the code at the terminal to redeem it.", new Vector2(0, 55), new Vector2(1000, 100), 22);
            scannerPurchaseButton = PrototypePanelLayout.Button(toolsPage.transform, "", new Vector2(0, -70), new Vector2(500, 55), BuyScanner);
            scannerPurchaseLabel = scannerPurchaseButton.GetComponentInChildren<TMP_Text>();
            toolsFeedback = PrototypePanelLayout.Text(toolsPage.transform, "", new Vector2(0, -160), new Vector2(1000, 55), 20);
        }

        public void BuyScanner()
        {
            if (handheldScanner != null) { handheldScanner.TryBuy(); }
            Refresh();
        }

        public void ShowCategory(int category)
        {
            for (int i = 0; i < manualContent.Count; i++) { manualContent[i].SetActive(manualVisibility[i] && VisibleOn(manualContent[i].name, category)); }
            foreach (GameObject item in manualContent)
            {
                var rect = (RectTransform)item.transform;
                switch (item.name)
                {
                    case "Balance": rect.anchoredPosition = category == 5 ? new Vector2(0, 172) : new Vector2(285, 160); break;
                    case "CarryUpgrade": rect.anchoredPosition = new Vector2(0, 90); break;
                    case "MovementUpgrade": rect.anchoredPosition = new Vector2(0, 22); break;
                    case "OpeningUpgrade": rect.anchoredPosition = new Vector2(0, -46); break;
                    case "UpgradeFeedback": rect.anchoredPosition = new Vector2(0, -124); break;
                }
            }
            home.SetActive(category == 6);
            navigation.SetActive(category != 6);
            automationPage.SetActive(category == 1);
            statisticsPage.SetActive(category == 2);
            progressionPage.SetActive(category == 3);
            toolsPage.SetActive(category == 4);
            Refresh();
        }

        private void Buy(EquipmentDefinition definition)
        {
            shop.Buy(definition);
            Refresh();
        }

        private void Update()
        {
            if (!terminal.IsOpen || Time.unscaledTime < nextRefresh) { return; }
            nextRefresh = Time.unscaledTime + .25f;
            Refresh();
        }

        private void Refresh()
        {
            if (wallet != null) wallet.text = economy.Wallet.Balance.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
            if (feedbackText == null) { return; }
            if (handheldScanner != null)
            {
                scannerPurchaseButton.interactable = !handheldScanner.IsOwned && economy.Wallet.Balance >= handheldScanner.PurchasePrice;
                scannerPurchaseLabel.text = handheldScanner.IsOwned ? "Owned / Q to equip" : "Buy 1 scanner / " + Money.Format(handheldScanner.PurchasePrice);
                toolsFeedback.text = Money.Format(economy.Wallet.Balance) + "  |  " + handheldScanner.Feedback;
            }
            for (int i = 0; i < equipmentLabels.Count; i++)
            {
                EquipmentDefinition definition = shop.Definitions[i];
                bool unlocked = shop.IsUnlocked(definition);
                int pending = shop.GetPendingCount(definition);
                equipmentLabels[i].text = definition.DisplayName + "  /  " + Money.Format(definition.Price) + "\n" + definition.Description + "\n" +
                    (unlocked ? "Unlocked" : shop.GetUnlockDescription(definition)) + "  |  Unplaced: " + pending;
                purchaseButtons[i].interactable = unlocked && economy.Wallet.Balance >= definition.Price;
            }
            feedbackText.text = Money.Format(economy.Wallet.Balance) + "  |  " + shop.Feedback;
            GameStatistics statistics = economy.Statistics;
            statisticsText.text = "PRODUCTION STATISTICS\n\n" +
                $"Bottles opened: {statistics.OpenedBottles}   /   Automatic: {statistics.AutomaticallyOpenedBottles}\n" +
                $"Codes submitted: {statistics.SubmittedCodes}   /   Winning: {statistics.WinningCodes}\n" +
                $"Bottles recycled: {statistics.RecycledBottles}\nTotal earnings: {Money.Format(economy.Wallet.TotalEarned)}\n\n" +
                $"LAST 60 SECONDS\nOpened / minute: {statistics.BottlesOpenedPerMinute}\nCodes / minute: {statistics.CodesScannedPerMinute}\nIncome / minute: {Money.Format(statistics.MoneyEarnedPerMinute)}";
            var progress = new StringBuilder("MILESTONES\n");
            foreach (MilestoneDefinition milestone in milestones.Milestones)
            {
                progress.Append(milestone.IsCompleted ? "[DONE] " : "[ ] ").Append(milestone.Name).Append("  /  ")
                    .Append(milestones.GetProgress(milestone)).Append('/').Append(milestone.Target).Append("  /  +")
                    .Append(Money.Format(milestone.Reward)).Append('\n').Append(milestone.Description).Append('\n');
            }
            progress.Append("\nEQUIPMENT UNLOCKS\n");
            foreach (EquipmentDefinition definition in shop.Definitions)
            {
                progress.Append(definition.DisplayName).Append(": ").Append(shop.IsUnlocked(definition) ? "Unlocked" : shop.GetUnlockDescription(definition)).Append('\n');
            }
            progressionText.text = progress.ToString();
        }
    }
}
