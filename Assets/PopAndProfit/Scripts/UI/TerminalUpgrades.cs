using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private const int PlayerUpgradePage = 5;
        private const int AutomationUpgradePage = 8;
        private readonly List<UpgradeRow> upgradeRows = new();
        private Button playerTab, factoryTab;
        private TMP_Text upgradeFeedback;
        private float nextUpgradeClick;

        private sealed class UpgradeRow
        {
            public UpgradeDefinition Definition;
            public TMP_Text Details, ButtonText;
            public Button Purchase;
            public int DisplayedLevel;
        }

        private void CreateUpgradePages()
        {
            factoryTab = Action(terminalContent,"Автоматизація",-278,150,128,34,()=>ShowCategory(AutomationUpgradePage));
            playerTab = Action(terminalContent,"Гравець",-174,150,79,34,()=>ShowCategory(PlayerUpgradePage));
            var page = pages[AutomationUpgradePage];
            var viewport = Surface(page,"Upgrade list",0,-20,906,400,Base);
            viewport.GetComponent<SodaHudGraphic>().raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var definitions = economy.Upgrades.Definitions;
            var content = Surface(viewport,"Factory upgrades",0,0,886,definitions.Count*89,Base);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f,1);
            content.anchoredPosition = new Vector2(-6,0);
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            var track = Surface(page,"Scroll track",448,-20,6,400,Soft);
            float handleHeight = Mathf.Min(400,160000f/content.sizeDelta.y);
            var handle = Surface(track,"Position",0,0,6,handleHeight,Amber);
            void Position(Vector2 value) => handle.anchoredPosition = new Vector2(0,(Mathf.Clamp01(value.y)-.5f)*(400-handleHeight));
            Position(Vector2.up);
            scroll.onValueChanged.AddListener(Position);
            upgradeFeedback = Left(page,"Діє для всіх наявних і майбутніх машин цього типу.",0,-235,892,15,Muted,26);
            foreach (var definition in definitions)
            {
                var panel = Surface(content,definition.Name,0,-40-upgradeRows.Count*89,886,80,Card);
                panel.anchorMin = panel.anchorMax = new Vector2(.5f,1);
                var row = new UpgradeRow { Definition = definition };
                row.Details = Left(panel,"",-116,0,608,17,Color.white,76);
                row.Purchase = Action(panel,"↑",360,0,132,40,()=>BuyUpgrade(row),Mint);
                row.ButtonText = row.Purchase.GetComponentInChildren<TMP_Text>(true);
                upgradeRows.Add(row);
            }
        }

        private void ShowUpgradePages(int page)
        {
            bool factory = page == AutomationUpgradePage;
            bool showTabs = factory || page == PlayerUpgradePage;
            playerTab.gameObject.SetActive(showTabs);
            factoryTab.gameObject.SetActive(showTabs);
            Paint(playerTab,factory ? Soft : Amber);
            Paint(factoryTab,factory ? Amber : Soft);
        }

        private void BuyUpgrade(UpgradeRow row)
        {
            if (Time.unscaledTime < nextUpgradeClick) return;
            nextUpgradeClick = Time.unscaledTime + .35f;
            bool purchased = economy.Upgrades.TryBuy(row.Definition.Id, row.DisplayedLevel);
            upgradeFeedback.text = purchased ? row.Definition.Name + " · застосовано до всіх машин цього типу."
                : economy.Upgrades.LockedReason(row.Definition.Id) ?? "Покращення недоступне. Перевірте баланс.";
            RefreshGlobalUpgrades();
        }

        private void RefreshGlobalUpgrades()
        {
            if (currentPage != AutomationUpgradePage) return;
            var upgrades = economy.Upgrades;
            foreach (var row in upgradeRows)
            {
                var definition = row.Definition;
                var id = definition.Id;
                int level = row.DisplayedLevel = upgrades.Level(id);
                bool maximum = level >= definition.MaxLevel;
                string value = $"{upgrades.Value(id):0.##} {definition.Unit}";
                if (!maximum) value += $"  →  {upgrades.NextValue(id):0.##} {definition.Unit}";
                if (definition.IsModule) value = maximum ? "Активний" : "Потрібен контракт";
                string title = id == UpgradeId.HopperCapacity ? "Місткість бункера" :
                    id == UpgradeId.RecyclerCapacity ? "Місткість переробника" : definition.Name;
                row.Details.text = definition.IsModule ? $"<b>{title}</b>\n<size=13><color=#B8C9DD>Усі відкривачі</color></size>" :
                    $"<b>{title} · {level}/{definition.MaxLevel}</b>\n<size=13><color=#B8C9DD>{value} · для всіх машин цього типу</color></size>";
                string reason = upgrades.LockedReason(id);
                int price = upgrades.Price(id);
                row.Purchase.interactable = !maximum && reason == null && economy.Wallet.Balance >= price;
                row.ButtonText.text = maximum ? "Максимум" : reason != null && reason != "Недостатньо коштів" ? reason : $"↑ ${price}";
            }
        }
    }
}
