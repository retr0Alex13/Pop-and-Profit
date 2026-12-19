using TMPro;
using UnityEngine;

using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed class UpgradePanel : MonoBehaviour
    {
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private UnityEngine.UI.Button carryButton;
        [SerializeField] private UnityEngine.UI.Button movementButton;
        [SerializeField] private UnityEngine.UI.Button openingButton;
        [SerializeField] private TMP_Text carryLabel;
        [SerializeField] private TMP_Text movementLabel;
        [SerializeField] private TMP_Text openingLabel;
        [SerializeField] private TMP_Text feedback;
        private HandheldScannerShop scannerShop;
        private UnityEngine.UI.Button multiButton;
        private UnityEngine.UI.Button memoryButton;
        private TMP_Text multiLabel;
        private TMP_Text memoryLabel;
        private int displayedOpeningLevel = -1;
        private float nextOpeningClick;

        private RectTransform page;

        internal void Layout(RectTransform root)
        {
            page = root;
            feedback = Left(page,"",0,-216,886,16,Muted,44);
            openingButton = Row("Швидкість відкривання",135,82,BuyOpening,out openingLabel);
            carryButton = Row("Місткість рук",54,68,BuyCarry,out carryLabel);
            movementButton = Row("Швидкість руху",-21,68,BuyMovement,out movementLabel);
            openingButton.name = "OpeningUpgrade";
            carryButton.name = "CarryUpgrade";
            movementButton.name = "MovementUpgrade";
            RefreshOpening();
            if (!upgrades.IsCampaign) return;
            scannerShop = FindAnyObjectByType<HandheldScannerShop>(FindObjectsInactive.Include);
            multiButton = Row("Одночасне відкривання",-96,68,upgrades.BuyMulti,out multiLabel);
            memoryButton = Row("Пам’ять сканера",-171,68,()=>upgrades.BuyMemory(scannerShop != null ? scannerShop.Instance : null),out memoryLabel);
            feedback.rectTransform.anchoredPosition = new Vector2(0,-226);
        }

        private UnityEngine.UI.Button Row(string name,float y,float height,UnityEngine.Events.UnityAction buy,out TMP_Text detail)
        {
            var row = Surface(page,name,0,y,892,height,Card);
            Left(row,name,-161,13,524,18,Color.white);
            detail = Left(row,"",-121,-13,604,16,Muted);
            return Action(row,"↑",332,0,184,44,buy,Mint);
        }

        private static void Price(UnityEngine.UI.Button button,string price)
        {
            button.GetComponentInChildren<TMP_Text>(true).text = price == "MAX" ? "Максимум" : "↑ "+price;
        }

        private void BuyCarry()
        {
            upgrades.Buy(UpgradeType.CarryCapacity);
        }
        private void BuyMovement()
        {
            upgrades.Buy(UpgradeType.MovementSpeed);
        }
        private void BuyOpening()
        {
            if (Time.unscaledTime < nextOpeningClick || displayedOpeningLevel != upgrades.GetLevel(UpgradeType.OpeningSpeed)) return;
            if (upgrades.Buy(UpgradeType.OpeningSpeed)) nextOpeningClick = Time.unscaledTime + .35f;
        }

        private void RefreshOpening()
        {
            const UpgradeType speed = UpgradeType.OpeningSpeed;
            int level = upgrades.GetLevel(speed);
            if (level == displayedOpeningLevel) return;
            displayedOpeningLevel = level;
            bool maximum = upgrades.IsMaximum(speed);
            openingButton.interactable = !maximum;
            string price = maximum ? "MAX" : Money.Format(upgrades.GetPrice(speed));

            string Timing(ContainerType type)
            {
                string current = upgrades.OpeningSeconds(type, level).ToString("0.0#");
                return maximum ? current + " с" : $"{current} → {upgrades.OpeningSeconds(type, level + 1):0.0#} с";
            }

            Price(openingButton,price);
            openingLabel.text = $"Рівень {level}/{upgrades.MaximumOpeningLevel}     Пластик {Timing(ContainerType.Bottle)}    Банка {Timing(ContainerType.TinCan)}    Скло {Timing(ContainerType.Glass)}";
        }
        private void LateUpdate()
        {
            if (page == null || !page.gameObject.activeInHierarchy) return;
            Refresh(carryButton, carryLabel, UpgradeType.CarryCapacity);
            Refresh(movementButton, movementLabel, UpgradeType.MovementSpeed);
            RefreshOpening();
            feedback.text = upgrades.Feedback;
            if (multiButton == null) return;
            string multi = upgrades.MultiTitle;
            int split = multi.LastIndexOf('/');
            multiLabel.text = multi.Substring(0,split).TrimEnd()+"   ·   У межах місткості рук";
            Price(multiButton,multi.Substring(split+1).Trim());
            multiButton.interactable = upgrades.CanIncreaseBatch;
            var scanner = scannerShop != null ? scannerShop.Instance : null;
            memoryButton.interactable = scanner != null && !scanner.BatchEnabled;
            memoryLabel.text = scanner == null ? "Потрібен ручний сканер з розділу «Інструменти»" :
                !scanner.MemoryEnabled ? "Зберігати до 5 кодів" : "Перевірити всі збережені коди разом";
            Price(memoryButton, scanner == null || !scanner.MemoryEnabled ? "$50" : scanner.BatchEnabled ? "MAX" : "$100");
        }
        private void Refresh(UnityEngine.UI.Button button, TMP_Text label, UpgradeType type)
        {
            bool maximum = upgrades.IsMaximum(type);
            button.interactable = !maximum;
            int level = upgrades.GetLevel(type);
            string unit = type == UpgradeType.MovementSpeed ? " м/с" : " шт.";
            string value = $"{upgrades.GetValue(type, level):0.#}" + (maximum ? unit : $" → {upgrades.GetValue(type, level + 1):0.#}" + unit);
            label.text = $"Рівень {level}     {value}";
            Price(button,maximum ? "MAX" : Money.Format(upgrades.GetPrice(type)));
        }
        private void OnDestroy()
        {
            if (page == null) return;
            carryButton.onClick.RemoveListener(BuyCarry);
            movementButton.onClick.RemoveListener(BuyMovement);
            openingButton.onClick.RemoveListener(BuyOpening);
        }
    }
}
