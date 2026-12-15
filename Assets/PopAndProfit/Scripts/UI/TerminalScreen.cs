using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    public sealed class TerminalScreen : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private BottleStock stock;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private UnityEngine.UI.Button buyButton;
        [SerializeField] private UnityEngine.UI.Button buyTinCanButton;
        [SerializeField] private TMP_Text balance;
        [SerializeField] private TMP_Text monitorBalance;
        private decimal? displayedBalance;
        [SerializeField] private TMP_Text shopFeedback;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private UnityEngine.UI.Button submitButton;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text inspectedCode;
        [SerializeField] private HandheldScannerShop handheldScanner;
        [SerializeField] private UnityEngine.UI.Button pasteScannedCodeButton;
        public bool IsOpen => panel.activeSelf;
        private void Awake()
        {
            submitButton.onClick.AddListener(Submit);
            pasteScannedCodeButton.onClick.AddListener(PasteScannedCode);
            buyButton.onClick.AddListener(BuyBottle);
            buyTinCanButton.onClick.AddListener(BuyTinCan);
            closeButton.onClick.AddListener(Close);
            codeInput.onSubmit.AddListener(SubmitFromInput);
            panel.SetActive(false);
        }
        public event System.Action Opened;
        public void Open()
        {
            panel.SetActive(true);
            movement.SetBlocked(true);
            Opened?.Invoke();
            RefreshScannedCode();
        }
        public void PasteScannedCode()
        {
            if (string.IsNullOrEmpty(handheldScanner.LastScannedCode)) { return; }
            codeInput.text = handheldScanner.LastScannedCode;
            codeInput.caretPosition = codeInput.text.Length;
            feedback.text = "Scanned code pasted. Press Submit to redeem.";
        }
        private void RefreshScannedCode()
        {
            bool hasScan = !string.IsNullOrEmpty(handheldScanner.LastScannedCode);
            pasteScannedCodeButton.interactable = hasScan;
            inspectedCode.text = hasScan ? "Scanner memory: " + handheldScanner.LastScannedCode : "Scan a revealed cap to copy its code.";
        }
        public void Close()
        {
            panel.SetActive(false);
            movement.SetBlocked(false);
        }
        public void Submit()
        {
            RedemptionResult result = economy.Redeem(codeInput.text);
            switch (result.Status)
            {
                case RedemptionStatus.Invalid:
                    feedback.text = "Invalid code. Check the cap and try again.";
                    break;
                case RedemptionStatus.Unopened:
                    feedback.text = "Open the bottle before submitting its code.";
                    break;
                case RedemptionStatus.Duplicate:
                    feedback.text = "This code has already been submitted.";
                    break;
                case RedemptionStatus.Losing:
                    feedback.text = "Sorry, try again. Valid code, no prize this time ($0.00).";
                    break;
                case RedemptionStatus.Winning:
                    feedback.text = "WIN! Reward: " + Money.Format(result.Reward);
                    break;
            }
        }
        private void SubmitFromInput(string value)
        {
            Submit();
        }
        private void BuyBottle()
        {
            economy.BuyBottle();
        }
        private void BuyTinCan()
        {
            economy.BuyTinCan();
        }
        private void Update()
        {
            if (monitorBalance != null && displayedBalance != economy.Wallet.Balance)
            {
                displayedBalance = economy.Wallet.Balance;
                monitorBalance.text = Money.Format(displayedBalance.Value);
            }
            if (IsOpen)
            {
                balance.text = $"BALANCE  {Money.Format(economy.Wallet.Balance)}     STOCK  {stock.StockCount}/{stock.MaximumStock}";
                shopFeedback.text = economy.Feedback;
                buyButton.GetComponentInChildren<TMP_Text>().text = $"Buy 1 bottle  /  {Money.Format(economy.BottlePrice)}";
                buyTinCanButton.GetComponentInChildren<TMP_Text>().text = $"Buy 1 tin can  /  {Money.Format(economy.TinCanPrice)}";
            }
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }
        private void OnDestroy()
        {
            buyButton.onClick.RemoveListener(BuyBottle);
            buyTinCanButton.onClick.RemoveListener(BuyTinCan);
            submitButton.onClick.RemoveListener(Submit);
            pasteScannedCodeButton.onClick.RemoveListener(PasteScannedCode);
            closeButton.onClick.RemoveListener(Close);
            codeInput.onSubmit.RemoveListener(SubmitFromInput);
        }
    }
}
