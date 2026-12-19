using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Linq;

using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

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
        private readonly TMP_Text[] records = new TMP_Text[6];
        private bool styled;
        private TMP_Text lastCapCode;
        private RectTransform history;
        private int historyCount;
        private RectTransform memoryPanel;
        private TMP_Text memoryCount;
        private Button redeemAll;
        private RectTransform redemptionPage;
        private readonly Button[] memoryRows = new Button[HandheldCodeScanner.MemoryCapacity];
        private string selectedCode;
        private int lastSubmitFrame = -1;

        internal void LayoutCodes(RectTransform page)
        {
            styled = true;
            redemptionPage = page;
            var card = Surface(page,"Redemption",0,111,894,244,Card);
            Left(card,"КОД ПІД КРИШКОЮ",-260,97,342,11,Amber);
            codeInput.transform.SetParent(card,false);
            codeInput.gameObject.SetActive(true);
            Place((RectTransform)codeInput.transform,.5f,.5f,-48,51,766,70);
            codeInput.image.color = Color.clear;
            var inputBorder = Surface(card,"Контур поля",-48,51,766,70,new Color32(98,112,132,255),18);
            var inputSurface = Surface(card,"Поле коду",-48,51,762,66,Rail,16);
            inputBorder.SetAsFirstSibling();
            inputSurface.SetSiblingIndex(1);
            codeInput.fontAsset = Face();
            codeInput.textComponent.color = Color.white;
            codeInput.textComponent.fontSize = 26;
            codeInput.customCaretColor = true;
            codeInput.caretColor = Mint;
            if (codeInput.placeholder is TMP_Text placeholder)
            {
                placeholder.font = Face();
                placeholder.text = "8 символів з кришки";
                placeholder.color = new Color32(130,147,168,255);
            }
            if (codeInput.textViewport != null && codeInput.textViewport != codeInput.transform)
                Stretch(codeInput.textViewport,14,9);
            Stretch(codeInput.textComponent.rectTransform,0,0);
            if (codeInput.placeholder is TMP_Text hint) Stretch(hint.rectTransform,0,0);
            codeInput.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            if (codeInput.placeholder is TMP_Text prompt) prompt.alignment = TextAlignmentOptions.MidlineLeft;
            pasteScannedCodeButton.onClick.RemoveListener(PasteScannedCode);
            submitButton.onClick.RemoveListener(Submit);
            pasteScannedCodeButton = Action(card,"Вставити",386,51,89,40,PasteScannedCode);
            submitButton = Action(card,"Перевірити код  ↵",0,-25,862,40,Submit,Mint);
            inspectedCode = Left(card,"",-215,-61,432,14,Muted,24);
            var capPanel = Surface(card,"Останній код кришки",223,-85,412,64,Rail,11);
            Left(capPanel,"ОСТАННІЙ КОД КРИШКИ",0,20,379,11,Amber,19);
            lastCapCode = Left(capPanel,"",0,-8,379,36,Color.white,43);
            lastCapCode.enableAutoSizing = false;
            lastCapCode.characterSpacing = 5;
            feedback = Left(card,"",-215,-96,432,14,Amber,36);
            history = Surface(page,"History",0,-24,894,55,Card);
            history.pivot = new Vector2(.5f,1);
            history.anchoredPosition = new Vector2(0,-24);
            Left(history,"Останні перевірки",-228,-27,400,17,Color.white).rectTransform.anchorMin = new Vector2(.5f,1);
            ((RectTransform)history.GetChild(0)).anchorMax = new Vector2(.5f,1);
            for (int i=0;i<records.Length;i++)
            {
                var line = Surface(history,"Line",0,-52-26*i,856,1,Soft);
                line.anchorMin = line.anchorMax = new Vector2(.5f,1);
                line.gameObject.SetActive(false);
                records[i] = Left(history,"",0,-65-i*26,854,14,Muted,25);
                records[i].rectTransform.anchorMin = records[i].rectTransform.anchorMax = new Vector2(.5f,1);
            }
            memoryPanel = Surface(page,"Пам’ять сканера",231,-134,432,218,Card);
            memoryCount = Left(memoryPanel,"",0,84,402,16,Color.white);
            for (int i=0;i<memoryRows.Length;i++)
            {
                int index = i;
                memoryRows[i] = Action(memoryPanel,"Код пам’яті",0,53-i*27,398,25,()=>SelectMemory(index));
                memoryRows[i].GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
            }
            redeemAll = Action(memoryPanel,"Перевірити всі",0,-87,398,32,RedeemMemory,Mint);
        }

        private static void Stretch(RectTransform rect,float x,float y)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(x,y);
            rect.offsetMax = new Vector2(-x,-y);
        }

        private void SelectMemory(int index)
        {
            var scanner = handheldScanner?.Instance;
            if (scanner == null || index >= scanner.Memory.Count) return;
            selectedCode = scanner.Memory[index];
            codeInput.text = selectedCode;
            RefreshScannedCode();
        }

        private void RedeemMemory()
        {
            var scanner = handheldScanner?.Instance;
            if (scanner == null || !scanner.IsOwned || !scanner.BatchEnabled) return;
            int accepted = 0;
            decimal total = 0;
            foreach (var code in scanner.Memory.ToArray())
            {
                var result = CheckCode(code);
                if (!result.Accepted) continue;
                accepted++;
                total += result.Reward;
            }
            feedback.text = $"Прийнято {accepted} / {scanner.Memory.Count} · Виграші {Money.Format(total)}";
            feedback.color = Mint;
            scanner.ClearMemory();
            selectedCode = null;
            RefreshScannedCode();
        }

        private void RefreshMemory(HandheldCodeScanner scanner)
        {
            if (!styled) return;
            bool enabled = scanner != null && scanner.IsOwned && scanner.MemoryEnabled;
            memoryPanel.gameObject.SetActive(enabled);
            float width = enabled ? 434 : 894;
            history.anchoredPosition = new Vector2(enabled ? -230 : 0,-24);
            history.sizeDelta = new Vector2(width,55+26*historyCount);
            var title = (RectTransform)history.GetChild(0);
            title.anchoredPosition = new Vector2(213-width/2,-27);
            for (int i=0;i<records.Length;i++)
            {
                ((RectTransform)history.GetChild(2*i+1)).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-34);
                records[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-34);
            }
            if (!enabled) return;
            memoryCount.text = $"Пам’ять сканера · {scanner.Memory.Count} / {HandheldCodeScanner.MemoryCapacity}";
            for (int i=0;i<memoryRows.Length;i++)
            {
                var row = memoryRows[i];
                row.gameObject.SetActive(i < scanner.Memory.Count);
                if (i >= scanner.Memory.Count) continue;
                string code = scanner.Memory[i];
                string status = stock.Ledger.GetBlockReason(code) switch
                {
                    RedemptionStatus.Duplicate => "Уже перевірено",
                    RedemptionStatus.Invalid => "Невідомий",
                    RedemptionStatus.Unopened => "Не відкрито",
                    _ => "Готовий"
                };
                row.GetComponentInChildren<TMP_Text>().text = code+"   ·   "+status;
                Paint(row,code == selectedCode ? Amber : Soft);
            }
            redeemAll.gameObject.SetActive(scanner.BatchEnabled);
            redeemAll.interactable = scanner.Memory.Count > 0;
        }

        internal void FocusCodes()
        {
            RefreshScannedCode();
            codeInput.ActivateInputField();
        }

        internal RedemptionResult CheckCode(string code)
        {
            var result = economy.Redeem(code);
            if (styled && (result.Status == RedemptionStatus.Winning || result.Status == RedemptionStatus.Losing))
            {
                for (int i=records.Length-1;i>0;i--) records[i].text = records[i-1].text;
                string prize = result.Status == RedemptionStatus.Winning ? "+" + Money.Format(result.Reward) : "Без виграшу";
                records[0].text = $"<color=#FFD486>{code.Trim().ToUpperInvariant()}</color>   ·   {prize}";
                historyCount = Mathf.Min(records.Length,historyCount+1);
                history.GetChild(2*historyCount-1).gameObject.SetActive(true);
                RefreshMemory(handheldScanner?.Instance);
            }
            return result;
        }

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
            if (inventory.IsOpening || movement.IsPaused) return;
            panel.SetActive(true);
            movement.SetBlocked(true);
            Opened?.Invoke();
            RefreshScannedCode();
        }
        public void PasteScannedCode()
        {
            if (handheldScanner == null || string.IsNullOrEmpty(handheldScanner.LastScannedCode)) { return; }
            codeInput.text = handheldScanner.LastScannedCode;
            codeInput.caretPosition = codeInput.text.Length;
            feedback.color = Muted;
            feedback.text = "Код вставлено. Натисніть «Перевірити код».";
        }
        private void RefreshScannedCode()
        {
            bool owned = handheldScanner != null && handheldScanner.IsOwned;
            bool hasScan = owned && !string.IsNullOrEmpty(handheldScanner.LastScannedCode);
            pasteScannedCodeButton.interactable = hasScan;
            var held = inventory.ActiveBottle;
            string cap = inventory.HeldCap != null ? inventory.HeldCap.ReadableCode : held != null && held.IsOpened ? held.RevealedCode : inventory.LastInspectedCode;
            inspectedCode.text = "Сканер · " + (!owned ? "не придбано" : hasScan ? handheldScanner.LastScannedCode : "буфер порожній");
            if (lastCapCode != null) lastCapCode.text = string.IsNullOrEmpty(cap) ? "—" : cap;
            RefreshMemory(handheldScanner?.Instance);
        }
        public void Close()
        {
            codeInput.DeactivateInputField();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            panel.SetActive(false);
            movement.SetBlocked(false);
        }
        public void Submit()
        {
            lastSubmitFrame = Time.frameCount;
            RedemptionResult result = CheckCode(codeInput.text);
            feedback.color = result.Accepted && result.Reward < 100 ? Mint : Amber;
            RefreshScannedCode();
            switch (result.Status)
            {
                case RedemptionStatus.Invalid:
                    feedback.text = "Невірний код. Перевірте напис під кришкою.";
                    break;
                case RedemptionStatus.Unopened:
                    feedback.text = "Спочатку відкрийте напій.";
                    break;
                case RedemptionStatus.Duplicate:
                    feedback.text = "Цей код уже перевірено.";
                    break;
                case RedemptionStatus.Losing:
                    feedback.text = "Код дійсний. Цього разу без виграшу.";
                    break;
                case RedemptionStatus.Winning:
                    feedback.text = RewardMessage(result);
                    break;
            }
        }

        internal static string RewardMessage(RedemptionResult result)
        {
            if (result.IsJackpot) return "Головний приз! +" + Money.Format(result.Reward);
            if (result.Reward >= 100) return "Великий виграш · +" + Money.Format(result.Reward);
            return result.Reward > 0 ? "+" + Money.Format(result.Reward) : "Код дійсний. Без виграшу.";
        }
        private void SubmitFromInput(string value)
        {
            if (!IsOpen || styled && !redemptionPage.gameObject.activeInHierarchy) return;
            if (lastSubmitFrame == Time.frameCount) return;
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
            if (IsOpen && !styled)
            {
                balance.text = economy.Rules.V3
                    ? $"BALANCE  {Money.Format(economy.Wallet.Balance)}     STOCK  {stock.StockCount + stock.StoredCount}"
                    : $"BALANCE  {Money.Format(economy.Wallet.Balance)}     STOCK  {stock.StockCount}/{stock.MaximumStock}";
                shopFeedback.text = economy.Feedback;
                buyButton.GetComponentInChildren<TMP_Text>().text = $"Buy 1 bottle  /  {Money.Format(economy.BottlePrice)}";
                buyTinCanButton.GetComponentInChildren<TMP_Text>().text = $"Buy 1 tin can  /  {Money.Format(economy.TinCanPrice)}";
            }
            if (IsOpen && styled && redemptionPage.gameObject.activeInHierarchy &&
                Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                var current = EventSystem.current;
                if (current != null)
                {
                    var order = new System.Collections.Generic.List<Selectable> { codeInput };
                    if (pasteScannedCodeButton.interactable) order.Add(pasteScannedCodeButton);
                    order.Add(submitButton);
                    order.AddRange(memoryRows.Where(row => row.gameObject.activeInHierarchy));
                    if (redeemAll.gameObject.activeInHierarchy && redeemAll.interactable) order.Add(redeemAll);
                    int index = order.FindIndex(item=>item.gameObject==current.currentSelectedGameObject);
                    bool reverse = Keyboard.current.shiftKey.isPressed;
                    int next = index < 0 ? (reverse ? order.Count-1 : 0) : (index+(reverse ? order.Count-1 : 1))%order.Count;
                    order[next].Select();
                }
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
