using TMPro;
using UnityEngine;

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
        private void Awake()
        {
            carryButton.onClick.AddListener(BuyCarry);
            movementButton.onClick.AddListener(BuyMovement);
            openingButton.onClick.AddListener(BuyOpening);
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
            upgrades.Buy(UpgradeType.OpeningSpeed);
        }
        private void LateUpdate()
        {
            Refresh(carryButton, carryLabel, UpgradeType.CarryCapacity, "Carry");
            Refresh(movementButton, movementLabel, UpgradeType.MovementSpeed, "Move");
            Refresh(openingButton, openingLabel, UpgradeType.OpeningSpeed, "Open");
            feedback.text = upgrades.Feedback;
        }
        private void Refresh(UnityEngine.UI.Button button, TMP_Text label, UpgradeType type, string title)
        {
            bool maximum = upgrades.IsMaximum(type);
            button.interactable = !maximum;
            int level = upgrades.GetLevel(type);
            string unit = type == UpgradeType.OpeningSpeed ? "s" : type == UpgradeType.MovementSpeed ? " m/s" : " slots";
            string value = $"{upgrades.GetValue(type, level):0.#}" + (maximum ? unit : $" > {upgrades.GetValue(type, level + 1):0.#}" + unit);
            label.text = title + " " + value + $"  |  L{level}  |  " + (maximum ? "MAX" : Money.Format(upgrades.GetPrice(type)));
        }
        private void OnDestroy()
        {
            carryButton.onClick.RemoveListener(BuyCarry);
            movementButton.onClick.RemoveListener(BuyMovement);
            openingButton.onClick.RemoveListener(BuyOpening);
        }
    }
}


