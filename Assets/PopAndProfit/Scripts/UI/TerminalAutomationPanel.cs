using System.Collections.Generic;
using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;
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
        private Button scannerPurchaseButton;
        private TMP_Text toolsFeedback, feedbackText;
        private readonly List<TMP_Text> equipmentLabels = new();
        private readonly List<Button> purchaseButtons = new();
        private readonly TMP_Text[] metrics = new TMP_Text[5];
        private float nextRefresh;

        private void Start()
        {
            CreateHome();
            CreateAutomationPage();
            CreateToolsPage();
            CreateUpgradePages();
            CreateSuppliers();
            FindAnyObjectByType<BuildMenu>()?.Layout(pages[BuildPage],terminal,this);
            terminal.LayoutCodes(pages[6]);
            terminalContent.parent.GetComponent<UpgradePanel>().Layout(pages[5]);
            string[] names = {"Відкрито", "Перевірено кодів", "Перероблено", "Виграші", "Останні 60 секунд"};
            for (int i=0;i<names.Length;i++)
            {
                var card = Surface(pages[2], names[i], 0, 193-i*92, 894, 80, Card);
                Left(card,names[i],-295,13,270,17,Color.white);
                Left(card,i == 4 ? "Фактична продуктивність" : "Від початку гри",-285,-14,290,13,Muted);
                metrics[i] = Label(card,"",143,0,574,76,14,Color.white,TextAlignmentOptions.Right);
            }
            CreateProgressPage();
            CreateCampaignPage();
            CreateFactoryPage();
            terminal.Opened += ShowHome;
            ShowHome();
        }

        private void CreateAutomationPage()
        {
            const float step = 94;
            var viewport = Surface(pages[1],"Equipment list",0,12,900,444,Base);
            viewport.GetComponent<SodaHudGraphic>().raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = Surface(viewport,"Equipment",0,0,894,step*shop.Definitions.Count,Base);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f,1);
            content.anchoredPosition = Vector2.zero;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42;
            for (int i=0;i<shop.Definitions.Count;i++)
            {
                var definition = shop.Definitions[i];
                var row = Surface(content,definition.DisplayName,0,-40-i*step,894,80,Card);
                row.anchorMin = row.anchorMax = new Vector2(.5f,1);
                Left(row,definition.DisplayName,-140,13,580,17,Color.white);
                equipmentLabels.Add(Left(row,"",-118,-14,624,13,Muted,26));
                purchaseButtons.Add(Action(row,"Купити · "+$"${definition.Price}",365,0,130,40,()=>Buy(definition),Mint));
            }
            feedbackText = Left(pages[1],"",0,-227,880,13,Muted);
        }

        private void CreateToolsPage()
        {
            var card = Surface(pages[4],"Ручний сканер",0,131,894,208,Card);
            Surface(card,"Підкладка", -323,0,196,166,Rail);
            var texture = Resources.Load<Texture2D>("SodaOS/ScannerPreview");
            if (texture != null)
            {
                var art = new GameObject("Модель сканера",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(card,false);
                Place(art.rectTransform,.5f,.5f,-323,0,158,158);
                art.texture = texture;
                art.raycastTarget = false;
            }
            else Icon(card,TerminalArt.Design.ScanTool,-323,96);
            Left(card,"ІНСТРУМЕНТ",100,72,572,12,Amber);
            Left(card,"Ручний сканер",100,40,572,25,Color.white);
            Left(card,"Копіює код із кришки для перевірки в розділі «Коди».",100,4,572,16,Muted);
            Left(card,"Q · дістати / прибрати     ЛКМ · сканувати",100,-27,572,15,Muted);
            scannerPurchaseButton = Action(card,"Купити сканер",-93,-69,184,40,BuyScanner,Mint);
            var help = Surface(pages[4],"Як користуватися",0,-42,894,104,Card);
            Left(help,"Як користуватися",0,24,846,19,Color.white);
            Left(help,"Відкрийте тару → дістаньте сканер → наведіть на кришку → натисніть ЛКМ → вставте код у терміналі.",0,-15,846,15,Muted,44);
            toolsFeedback = Left(pages[4],"",0,-122,846,16,Amber,44);
        }

        public void BuyScanner()
        {
            if (handheldScanner != null) handheldScanner.TryBuy();
            Refresh();
        }

        private void Buy(EquipmentDefinition definition)
        {
            shop.Buy(definition);
            Refresh();
        }

        private void Update()
        {
            if (!terminal.IsOpen) return;
            Fit(terminalContent,1184,652);
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .2f;
            Refresh();
        }

        private void Refresh()
        {
            wallet.text = Money.Format(economy.Wallet.Balance);
            RefreshSuppliers();
            RefreshGlobalUpgrades();
            if (currentPage == 4 && handheldScanner != null)
            {
                scannerPurchaseButton.interactable = !handheldScanner.IsOwned;
                scannerPurchaseButton.GetComponentInChildren<TMP_Text>(true).text = handheldScanner.IsOwned ? "✓ Придбано" : "Купити · " + Money.Format(handheldScanner.PurchasePrice);
                toolsFeedback.text = handheldScanner.Feedback;
            }
            if (currentPage == 1)
            {
                for (int i=0;i<equipmentLabels.Count;i++)
                {
                    var definition = shop.Definitions[i];
                    bool unlocked = shop.IsUnlocked(definition);
                    equipmentLabels[i].text = $"В інвентарі · {shop.GetPendingCount(definition)}     " +
                        (unlocked ? "" : shop.GetUnlockDescription(definition));
                    purchaseButtons[i].interactable = unlocked && economy.Wallet.Balance >= definition.Price;
                }
                feedbackText.text = shop.Feedback;
            }
            if (currentPage == 2)
            {
                var s = economy.Statistics;
                metrics[0].text = $"{s.OpenedBottles} усього     ·     {s.AutomaticallyOpenedBottles} автоматично";
                metrics[1].text = $"{s.SubmittedCodes} перевірено     ·     {s.WinningCodes} виграшних";
                metrics[2].text = s.RecycledBottles.ToString();
                metrics[3].text = $"{Money.Format(s.TotalCodeWinnings)}     ·     Найбільший виграш  {Money.Format(s.BiggestReward)}";
                metrics[4].text = $"{s.BottlesOpenedPerMinute} відкрито    {s.CodesScannedPerMinute} кодів    {Money.Format(s.MoneyEarnedPerMinute)} дохід";
                if (economy.Rules.V3) metrics[4].text += $"\nКоди {Money.Format(s.CodeIncomePerMinute)}   Переробка {Money.Format(s.RefundsPerMinute)}" +
                    $"\nЗакупівлі {Money.Format(s.SupplyCostPerMinute)}   Чистий дохід {Money.Format(s.OperatingCashFlow)}";
            }
            if (currentPage == 3) RefreshProgressPage();
            if (currentPage == CampaignPage) RefreshCampaignPage();
            if (currentPage == FactoryPage) RefreshFactoryPage();
        }
    }
}
