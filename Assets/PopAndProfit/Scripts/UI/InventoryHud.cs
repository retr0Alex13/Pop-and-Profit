using TMPro;
using UnityEngine;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed class InventoryHud : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text openingHint;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private TMP_Text toolHint;
        private PlayerMovement movement;
        private GameObject hud, paused;
        private SodaHudGraphic ring;
        private TMP_Text build;
        private readonly TMP_Text[] supplies = new TMP_Text[3];
        private RectTransform dock, primary, construction;
        private BottleStock stock;
        private TMP_Text scannerState;
        private SodaHudGraphic scannerSlot;
        private GameObject capReadout;
        private TMP_Text capHeading, capCode;
        private string shownCapCode;
        private float pickupFeedbackUntil;
        private float capReadoutUntil;

        private void Awake()
        {
            movement = inventory.GetComponent<PlayerMovement>();
            stock = FindAnyObjectByType<BottleStock>();
            var root = status.transform.parent.parent;
            hud = root.gameObject;
            // The styled HUD is assembled when Play begins.
            if (TryGetComponent<Canvas>(out var canvas)) canvas.enabled = true;
            var crosshair = transform.Find("Crosshair");
            if (crosshair != null) crosshair.gameObject.SetActive(false);
            var legacy = root.Find("ControlsHint");
            if (legacy != null) legacy.gameObject.SetActive(false);
            Plate(root, "Reticle edge", 0, 0, 10, 10, new Color32(17, 34, 55, 165));
            Plate(root, "Reticle", 0, 0, 6, 6, Color.white);
            ring = Plate(root, "Opening ring", 0, 0, 54, 54, Amber);
            ring.gameObject.SetActive(false);

            Restyle((RectTransform)status.transform.parent, 0, 1, 241, -46, 96, 49);
            scannerSlot = Plate(root,"Слот сканера",430,-46,256,49,Navy,12,0,1);
            Icon(scannerSlot.transform,TerminalArt.Design.Code,-104,23).color = Mint;
            scannerState = Label(scannerSlot.transform,"",14,0,198,44,14,Color.white,TextAlignmentOptions.Left);
            scannerSlot.gameObject.SetActive(false);
            Icon(status.transform.parent, TerminalArt.Design.Carry, -29, 26);
            Style(status, 13, 0, 68, 42, 18, Color.white);
            var drawer = Plate(root, "Supply stock", 90, 75, 128, 150, Navy, 14, 0, .13f);
            Label(drawer.transform, "ЗАПАСИ", 0, 56, 103, 20, 11, Amber, TextAlignmentOptions.Left);
            for (int i = 0; i < supplies.Length; ++i)
            {
                var row = Plate(drawer.transform, "Stock row", 0, 25 - i * 37, 106, 32, new Color32(42,58,79,255), 8);
                supplies[i] = Label(row.transform, "", 0, 0, 92, 28, 14, Color.white, TextAlignmentOptions.Left);
            }
            dock = (RectTransform)openingHint.transform.parent;
            Place(dock, .5f, 0, 0, 47, 544, 52);
            foreach (var g in dock.GetComponents<UnityEngine.UI.Graphic>()) g.enabled = false;
            primary = Plate(dock, "Action", 0, 0, 154, 36, Amber, 9).rectTransform;
            openingHint.transform.SetParent(primary, false);
            Icon(primary, TerminalArt.Design.Drink,-57,20).color = Navy;
            Style(openingHint, 12, 0, 122, 34, 14, Navy);
            construction = Plate(dock, "Build", 0, 0, 166, 36, new Color32(42,58,79,255), 9).rectTransform;
            Icon(construction, TerminalArt.Design.Factory, -63, 20).color = Muted;
            build = Label(construction, "", 12, 0, 132, 34, 14, Color.white);
            Plate(dock, "Surface", 0, 0, 544, 50, Navy).transform.SetAsFirstSibling();
            capReadout = Plate(root,"Останній код кришки",0,141,326,86,Navy,13,.5f,0).gameObject;
            capHeading = Label(capReadout.transform,"ОСТАННІЙ КОД КРИШКИ",0,26,300,22,12,Amber);
            capCode = Label(capReadout.transform,"",0,-11,302,56,43,Color.white);
            capCode.characterSpacing = 7;
            capReadout.SetActive(false);

            var strip = (RectTransform)feedback.transform.parent;
            Restyle(strip, .5f, 0, 0, 101, 360, 40);
            Style(feedback, 0, 0, 348, 38, 14, Color.white);
            Restyle((RectTransform)toolHint.transform.parent, .5f, 0, 0, 150, 564, 42);
            Style(toolHint, 0, 0, 540, 37, 16, Color.white);
            paused = Plate(root, "Paused", 0, 88, 284, 58, Navy).gameObject;
            Label(paused.transform, "ПАУЗА   ·   P — продовжити", 0, 0, 268, 44, 17, Amber);
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.OnConveyorPickup += ShowConveyorPickup;
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.OnConveyorPickup -= ShowConveyorPickup;
        }

        private void ShowConveyorPickup() => pickupFeedbackUntil = Time.unscaledTime + 1.4f;

        private void StockRow(int index, string product, ContainerType type)
        {
            int count = stock.SupplyCount(type);
            supplies[index].text = $"{product}  ×  {count}";
            supplies[index].color = count > 0 && inventory.ActiveBottle == null ? Color.white : Muted;
        }

        private void LateUpdate()
        {
            hud.SetActive(!movement.IsBlocked);
            bool busy = inventory.IsOpening;
            bool pause = movement.IsPaused;
            paused.SetActive(pause);
            ring.gameObject.SetActive(busy);
            if (busy) ring.SetProgress(inventory.OpeningProgress);
            dock.gameObject.SetActive(!movement.IsBlocked);
            if (movement.IsBlocked)
            {
                capReadout.SetActive(false);
                toolHint.transform.parent.gameObject.SetActive(false);
                feedback.transform.parent.gameObject.SetActive(false);
                return;
            }
            string inspectedCode = inventory.LastInspectedCode;
            if (shownCapCode != inspectedCode)
            {
                shownCapCode = inspectedCode;
                capReadoutUntil = Time.unscaledTime + 5f;
            }
            var bottle = inventory.ActiveBottle;
            bool held = bottle != null && !tools.OccupiesHands;
            string heldCode = inventory.HeldCap != null ? inventory.HeldCap.ReadableCode :
                held && bottle.IsOpened ? bottle.RevealedCode : string.Empty;
            bool showHeldCode = !string.IsNullOrEmpty(heldCode);
            bool showRecentCode = !held && !string.IsNullOrEmpty(inspectedCode) && Time.unscaledTime < capReadoutUntil;
            capReadout.SetActive(!pause && !tools.OccupiesHands && (showHeldCode || showRecentCode));
            capHeading.text = showHeldCode ? "КОД КРИШКИ" : "ОСТАННІЙ КОД КРИШКИ";
            capCode.text = showHeldCode ? heldCode : inspectedCode;
            status.text = $"{inventory.Count} / {inventory.Capacity}";
            if (stock != null)
            {
                StockRow(0, "Пластик", ContainerType.Bottle);
                StockRow(1, "Банка", ContainerType.TinCan);
                StockRow(2, "Скло", ContainerType.Glass);
            }
            string product = !held ? "" : bottle.ContainerType == ContainerType.Bottle ? "Пластик" :
                bottle.ContainerType == ContainerType.TinCan ? "Банка" : "Скло";
            var device = tools.OwnedScanner;
            scannerSlot.gameObject.SetActive(device != null && !pause);
            if (device != null)
            {
                bool notice = tools.ScannerEquipped && Time.unscaledTime < device.ScanNoticeUntil;
                scannerState.text = notice ? device.ScanNotice : tools.ScannerEquipped ? "Q · Прибрати сканер" : "Q · Дістати сканер";
                scannerState.color = notice ? (device.LastScanSucceeded ? Mint : Amber) : Color.white;
            }
            bool showTool = tools.OccupiesHands && !tools.ScannerEquipped && !pause;
            toolHint.transform.parent.gameObject.SetActive(showTool);
            if (showTool) toolHint.text = tools.Hint;
            feedback.text = tools.Crate != null ? tools.Crate.Contents :
                tools.OccupiesHands ? "" :
                inventory.HeldCap != null ? "" :
                !held ? "" :
                bottle.IsOpened ? "" :
                product + (inventory.Count > 1 ? " · Закрито · Tab · Змінити" : " · Закрито");
            if (Time.unscaledTime < pickupFeedbackUntil) feedback.text = "Тару взято";
            openingHint.text = pause ? "P · Продовжити" : busy ? "Відкривається…" :
                tools.Crate != null ? "G · Поставити" : tools.ScannerEquipped ? "" :
                tools.OccupiesHands ? "ЛКМ · Розмістити" : inventory.HeldCap != null ? "G · Кинути кришку" :
                !held ? "" : bottle.IsOpened ? "E · Здати в бак" : "ЛКМ · Відкрити";
            feedback.transform.parent.gameObject.SetActive(feedback.text.Length > 0);
            bool action = openingHint.text.Length > 0;
            primary.gameObject.SetActive(action);
            float width = 180 + (action ? 161 : 0);
            ((RectTransform)dock.GetChild(0)).sizeDelta = new Vector2(width, 50);
            primary.anchoredPosition = new Vector2(84 - width / 2, 0);
            construction.anchoredPosition = new Vector2(width / 2 - 90, 0);
            build.text = "B · Будівництво";
            build.color = busy || pause || tools.Crate != null ? Muted : Color.white;
        }
    }
}
