using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed class MachineManagementPanel : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private RectTransform canvas;
        private EquipmentInstance selected;
        private GameObject panel;
        private TMP_Text information, machineName, machineStatus;
        private TMP_Text feedback;
        private Button toggleButton;
        private Button actionButton;
        private Button recoverButton;
        private Button productButton;
        private Button purchasingButton;
        private Button decreaseReserve;
        private Button increaseReserve;
        private float nextRefresh;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Start()
        {
            panel = Surface(canvas,"Machine management",0,0,830,634,Base,22).gameObject;
            var backdrop = Surface(panel.transform,"Backdrop",0,0,6000,3600,new Color32(6,19,38,145));
            backdrop.GetComponent<SodaHudGraphic>().raycastTarget = true;
            Surface(panel.transform,"Window",0,0,830,634,Base,22);
            var header = Surface(panel.transform,"Header",0,281,830,72,Rail,20);
            Left(header,"<color=#FFB347>SodaOS</color>    Керування обладнанням",0,0,748,24,Color.white);
            var card = Surface(panel.transform,"Status",0,129,766,212,Card);
            machineName = Left(card,"",-117,75,488,22,Color.white);
            machineStatus = SodaHudGraphic.Label(card,"",245,75,234,36,17,Mint,TextAlignmentOptions.Right);
            Surface(card,"Line",0,52,724,1,Soft);
            information = Left(card,"",0,-23,724,18,Muted,144);
            information.enableAutoSizing = true;
            information.fontSizeMin = 14;
            information.fontSizeMax = 20;
            productButton = Control("Тара", -190, -4, () => SetProduct(false));
            purchasingButton = Control("Закупівлі", 190, -4, () => SetProduct(true));
            decreaseReserve = Control("Спільний резерв -$25", -190, -62, () => Adjust(-25));
            increaseReserve = Control("Спільний резерв +$25", 190, -62, () => Adjust(25));
            actionButton = Control("Завантажити / забрати", 0, -4, Interact, 740);
            recoverButton = Control("Повернути одну одиницю", 0, -62, Recover, 740);
            toggleButton = Control("Вимкнути", -190, -123, ToggleMachine);
            Control("Перемістити", 190, -123, Move);
            Control("Закрити  /  Esc", 0, -184, Close, 740);
            feedback = PrototypePanelLayout.Text(panel.transform, "", new Vector2(0, -254), new Vector2(750, 40), 17);
            feedback.alignment = TextAlignmentOptions.Center;
            panel.SetActive(false);
        }

        private Button Control(string label, float x, float y, UnityEngine.Events.UnityAction action, float width = 360)
        {
            return Action(panel.transform,label,x,y-14,width,46,action,label == "Завантажити / забрати" ? Mint : label == "Закрити  /  Esc" ? Amber : Soft);
        }

        public void Open(EquipmentInstance equipment)
        {
            if (movement.IsOpening || movement.IsPaused || equipment == null || placement.IsPlacing) return;
            selected = equipment;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            movement.SetBlocked(true);
            feedback.text = "У розділі «Покращення» можна оновити всі машини цього типу.";
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            selected = null;
            movement.SetBlocked(false);
        }

        private void Move()
        {
            EquipmentInstance equipment = selected;
            Close();
            placement.BeginMove(equipment);
        }

        private void ToggleMachine()
        {
            selected.SetOperational(!selected.IsOperational);
            feedback.text = selected.IsOperational ? "Машину ввімкнено." : "Машину зупинено. Вміст і прогрес збережено.";
            Refresh();
        }

        private void Interact()
        {
            selected.GetComponent<MachineManagementInteractable>()?.Interact();
            Refresh();
        }

        private void Adjust(int amount)
        {
            selected.GetComponent<AutoSupplier>().AdjustReserve(amount);
            Refresh();
        }

        private void SetProduct(bool togglePurchasing)
        {
            var supplier = selected.GetComponent<AutoSupplier>();
            if (togglePurchasing) supplier.Toggle();
            else supplier.NextProduct();
            feedback.text = "Зміна тари призупиняє закупівлі. Спочатку буде використано залишки.";
            Refresh();
        }

        private void Recover()
        {
            bool recovered = selected.TryGetComponent(out BottleHopper hopper) ? hopper.Recover() :
                selected.GetComponent<ConveyorSegment>().Recover(FindAnyObjectByType<PlayerInventory>());
            feedback.text = recovered ? "Повернуто одну одиницю тари." : "Перевірте запаси й звільніть місце в руках.";
            Refresh();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (selected == null || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .25f;
            Refresh();
        }

        private void Refresh()
        {
            if (selected == null) return;
            Fit((RectTransform)panel.transform,830,634);
            var machine = selected.GetComponent<IMachineStatus>();
            var supplier = machine as AutoSupplier;
            var hopper = machine as BottleHopper;
            var belt = machine as ConveyorSegment;
            var action = selected.GetComponent<MachineManagementInteractable>()?.DirectAction;
            actionButton.gameObject.SetActive(action != null);
            if (action != null) Label(actionButton, action.Prompt);
            recoverButton.gameObject.SetActive(hopper != null && hopper.Count > 0 ||
                belt != null && belt.IsOccupied && !belt.Container.IsOpened);
            Label(toggleButton, selected.IsOperational ? "Вимкнути" : "Увімкнути");
            productButton.gameObject.SetActive(supplier != null);
            purchasingButton.gameObject.SetActive(supplier != null);
            increaseReserve.gameObject.SetActive(supplier != null);
            decreaseReserve.gameObject.SetActive(supplier != null);
            if (supplier != null)
            {
                Label(productButton, "Тара · " + (supplier.Product == ContainerType.Bottle ? "Пластик" :
                    supplier.Product == ContainerType.TinCan ? "Банка" : "Скло"));
                Label(purchasingButton, supplier.PurchasingEnabled ? "Призупинити закупівлі" : "Увімкнути закупівлі");
            }
            string status = selected.IsOperational ? StatusLabel(machine.Status) : "Вимкнено";
            string name = selected.Definition != null ? selected.Definition.DisplayName : selected.name;
            machineName.text = name;
            machineStatus.text = status;
            machineStatus.color = selected.IsOperational ? Mint : Amber;
            information.text = $"Усередині  ·  {machine.Count} / {machine.Capacity}\n" +
                Ports(machine) + "\n" + Rates(machine) + "\n" + Compatibility(machine);
            if (supplier != null)
                information.text += $"\nСпільний резерв {Money.Format(supplier.Reserve)}    /    Баланс {Money.Format(economy.Wallet.Balance)}";
        }

        private static void Label(Button button, string text)
        {
            button.GetComponentInChildren<TMP_Text>().text = text;
        }

        private string Rates(IMachineStatus machine)
        {
            int Level(UpgradeId id) => economy.Upgrades.Level(id);
            switch (machine)
            {
                case ConveyorSegment belt:
                    return $"Швидкість конвеєра · рівень {Level(UpgradeId.BeltSpeed)}    /    {belt.Speed:0.##} м/с";
                case AutoSupplier supplier:
                    return $"Партія · рівень {Level(UpgradeId.SupplierBatch)}    /    {supplier.BatchSize} шт.    /    Місткість · рівень {Level(UpgradeId.SupplierCapacity)}\n" +
                        $"Інтервал замовлень · рівень {Level(UpgradeId.SupplierSpeed)}    /    {supplier.OrderInterval:0.##} с";
                case ContainerOpeningMachine opener:
                    return $"Відкривання · рівень {Level(UpgradeId.OpenerSpeed)}    /    {opener.Duration:0.##} с";
                case CodeScanner scanner:
                    return $"Сканування · рівень {Level(UpgradeId.ScannerSpeed)}    /    {scanner.Duration:0.##} с";
                case BottleHopper hopper:
                    return $"Видача · рівень {Level(UpgradeId.HopperSpeed)}    /    {hopper.Duration:0.##} с    /    Місткість · рівень {Level(UpgradeId.HopperCapacity)}";
                case BottleRecycler recycler:
                    return $"Переробка · рівень {Level(UpgradeId.RecyclerSpeed)}    /    {recycler.Duration:0.##} с    /    Місткість · рівень {Level(UpgradeId.RecyclerCapacity)}";
                default: return "";
            }
        }

        private string Compatibility(IMachineStatus machine)
        {
            const string all = "Пластик, банка, скло";
            string Available(bool cans, bool glass) => "Пластик" + (cans ? ", банка" : "") + (glass ? ", скло" : "");
            if (machine is ContainerOpeningMachine opener)
                return "Модулі обробки    /    " + Available(opener.Supports(ContainerType.TinCan), opener.Supports(ContainerType.Glass));
            if (machine is AutoSupplier supplier)
                return "Контракти    /    " + Available(economy.IsUnlocked(ContainerType.TinCan), economy.IsUnlocked(ContainerType.Glass)) +
                    (selected.IsOperational ? "\n" + supplier.Reason : "");
            if (machine is BottleHopper hopper && hopper.BlockReason != null)
                return "Закрито    /    " + all + "\n" + hopper.BlockReason;
            return "Підтримує    /    " + all;
        }

        internal static string Ports(IMachineStatus machine)
        {
            var receiver = machine as IConveyorReceiver;
            string input = receiver == null ? "Замовлення постачальника" : ConveyorConnections.HasInput(receiver) ? "Під’єднано" : "Немає лінії";
            string output = machine switch
            {
                AutoSupplier s => Output(s.OutputPosition, s.OutputDirection),
                ContainerOpeningMachine o => Output(o.OutputPosition, o.OutputDirection),
                CodeScanner c => Output(c.OutputPosition, c.OutputDirection),
                BottleHopper h => Output(h.OutputPosition, h.OutputDirection),
                ConveyorSegment b => Output(b.OutputPosition, b.OutputDirection),
                _ => "Виплата за переробку"
            };
            return $"Вхід    /    {input}       Вихід    /    {output}";

            string Output(Vector3 position, Vector3 direction) =>
                ConveyorConnections.FindReceiver(position, direction, receiver) == null ? "Немає лінії" : "Під’єднано";
        }
        internal static string StatusLabel(MachineStatus status)
        {
            switch (status)
            {
                case MachineStatus.WaitingForInput: return "Очікує на тару";
                case MachineStatus.OutputBlocked: return "Вихід заблоковано";
                case MachineStatus.StorageFull: return "Сховище заповнене";
                case MachineStatus.Working: return "У роботі";
                default: return "Очікування";
            }
        }
    }
}
