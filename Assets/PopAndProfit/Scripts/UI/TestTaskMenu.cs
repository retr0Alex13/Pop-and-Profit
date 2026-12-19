using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PopAndProfit
{
    [DefaultExecutionOrder(100)]
    public sealed class TestTaskMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRoot;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private ObjectiveTracker objectives;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TerminalScreen terminal;
        [SerializeField] private TerminalAutomationPanel terminalAutomation;
        [SerializeField] private MachineManagementPanel machinePanel;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private bool startOpen = true;
        private GameObject hudRoot;
        private GameObject menuRoot;
        private RectTransform taskBar;
        private TMP_Text taskTitle;
        private TMP_Text taskDetail;
        private TMP_Text progressText, rewardText, completionText;
        private float completionUntil;
        internal ObjectiveTracker Objectives => objectives;
        private TMP_Text menuTaskText;
        private TMP_Text menuWalletText;
        private Button completeTaskButton;
        private float nextRefresh;
        private bool isOpen;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            if (canvasRoot == null || objectives == null || movement == null) { enabled = false; return; }
            BuildInterface();
            if (objectives != null) { objectives.OnObjectiveChanged += Refresh; }
            if (objectives.Milestones != null) objectives.Milestones.OnMilestoneCompleted += ShowCompletion;
            Refresh();
        }

        private void Start() { SetOpen(Debug.isDebugBuild && startOpen); }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .25f;
                objectives.Refresh();
                Refresh();
            }
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                if (isOpen) { SetOpen(false); }
                else if (CanOpen()) { SetOpen(true); }
            }
            if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { SetOpen(false); }
            bool gameplayVisible = !isOpen && !movement.IsBlocked && (terminal == null || !terminal.IsOpen) && (machinePanel == null || !machinePanel.IsOpen) && (placement == null || !placement.IsPlacing);
            hudRoot.SetActive(gameplayVisible && !movement.IsPaused);
            completionText.transform.parent.gameObject.SetActive(Time.unscaledTime < completionUntil);
        }

        public void SetOpen(bool open)
        {
            if (isOpen == open) { return; }
            if (open && !CanOpen()) { return; }
            isOpen = open;
            menuRoot.SetActive(open);
            movement.SetBlocked(open);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        public void CompleteCurrentTaskForTest() { objectives.CompleteCurrentObjective(); Refresh(); }

        private bool CanOpen()
        {
            return !WarehouseSessionMenu.IsInstalled && !movement.IsOpening && !movement.IsPaused &&
                (terminal == null || !terminal.IsOpen) && (machinePanel == null || !machinePanel.IsOpen) &&
                (placement == null || !placement.IsPlacing) && !movement.IsBlocked;
        }

        private void BuildInterface()
        {
            hudRoot = new GameObject("Current Task HUD", typeof(RectTransform));
            RectTransform hud = (RectTransform)hudRoot.transform;
            hud.SetParent(canvasRoot, false);
            SodaHudGraphic.Place(hud,1,1,-193,-79,334,112);
            SodaHudGraphic.Plate(hud,"Objective",0,0,334,112,SodaHudGraphic.Navy,16);
            taskTitle = SodaUI.Left(hud,"",-46,32,210,16,Color.white);
            rewardText = SodaHudGraphic.Label(hud,"",107,32,88,28,13,SodaHudGraphic.Amber,TextAlignmentOptions.Right);
            taskDetail = SodaUI.Left(hud,"",0,6,302,12,SodaHudGraphic.Muted,28);
            SodaUI.Left(hud,"Поточна ціль",-86,-20,130,12,SodaHudGraphic.Muted);
            progressText = SodaHudGraphic.Label(hud,"",65,-20,174,23,13,Color.white,TextAlignmentOptions.Right);
            taskBar = SodaUI.ProgressBar(hud,0,-37,302);
            var toast = SodaHudGraphic.Plate(hud,"Objective confirmation",0,-82,334,44,SodaHudGraphic.Navy);
            completionText = SodaHudGraphic.Label(toast.transform,"",0,0,310,40,14,SodaHudGraphic.Mint);
            toast.gameObject.SetActive(false);
            RectTransform panel = PrototypePanelLayout.Panel(canvasRoot, "ТЕСТОВЕ МЕНЮ", new Vector2(620f, 500f));
            panel.anchorMin = new Vector2(.5f, .5f); panel.anchorMax = new Vector2(.5f, .5f); panel.anchoredPosition = Vector2.zero;
            menuRoot = panel.gameObject;
            PrototypePanelLayout.Text(panel, "ТЕСТОВЕ МЕНЮ", new Vector2(0f, 205f), new Vector2(540f, 46f), 30f).alignment = TextAlignmentOptions.Center;
            PrototypePanelLayout.Text(panel, "Кнопки нижче імітують ігровий прогрес.", new Vector2(0f, 165f), new Vector2(540f, 28f), 16f).alignment = TextAlignmentOptions.Center;
            menuTaskText = PrototypePanelLayout.Text(panel, "", new Vector2(0f, 126f), new Vector2(540f, 36f), 18f);
            menuWalletText = PrototypePanelLayout.Text(panel, "", new Vector2(0f, 96f), new Vector2(540f, 24f), 15f);
            PrototypePanelLayout.Button(panel, "+$1,000 для тестування", new Vector2(0f, 20f), new Vector2(400f, 48f), AddTestMoney);
            completeTaskButton = PrototypePanelLayout.Button(panel, "Завершити завдання (тест)", new Vector2(0f, -40f), new Vector2(400f, 48f), CompleteCurrentTaskForTest);
            PrototypePanelLayout.Button(panel, "Відкрити термінал", new Vector2(0f, -100f), new Vector2(400f, 48f), OpenTerminal);
            PrototypePanelLayout.Button(panel, "Закрити й продовжити", new Vector2(0f, -160f), new Vector2(400f, 48f), () => SetOpen(false));
            PrototypePanelLayout.Text(panel, "F1 — меню  /  Esc — продовжити", new Vector2(0f, -215f), new Vector2(540f, 28f), 16f).alignment = TextAlignmentOptions.Center;
            if (TryGetComponent<TestScenarios>(out var lab)) lab.BuildMenu(panel, this, movement);
            menuRoot.SetActive(false);
        }

        public void AddTestMoney()
        {
            if (objectives == null) { return; }
            objectives.Refresh();
            if (economy != null && economy.Wallet != null) { economy.Wallet.Credit(1000m); }
        }

        private void OpenTerminal()
        {
            if (terminal == null) { return; }
            SetOpen(false);
            terminal.Open();
            if (terminalAutomation != null) { terminalAutomation.ShowHome(); }
        }

        private void Refresh()
        {
            if (taskTitle == null || objectives == null) { return; }
            taskTitle.text = objectives.Title;
            taskDetail.text = objectives.Detail;
            rewardText.text = objectives.ActiveMilestone == null ? "" : "+" + Money.Format(objectives.ActiveMilestone.Reward);
            progressText.text = objectives.ProgressLabel;
            SodaUI.FillProgress(taskBar,objectives.ProgressFraction);
            menuTaskText.text = objectives.IsComplete ? "Усі завдання виконано" : "Завдання: " + objectives.Title;
            menuWalletText.text = economy == null || economy.Wallet == null ? "Гаманець недоступний" : "Баланс: " + Money.Format(economy.Wallet.Balance);
            if (completeTaskButton != null) { completeTaskButton.interactable = !objectives.IsComplete; }
        }

        private void ShowCompletion(MilestoneDefinition milestone)
        {
            completionText.text = $"✓ {milestone.Name} · +{Money.Format(milestone.Reward)}";
            completionUntil = Time.unscaledTime + 3.5f;
        }

        private void OnDestroy()
        {
            if (objectives == null) return;
            objectives.OnObjectiveChanged -= Refresh;
            if (objectives.Milestones != null) objectives.Milestones.OnMilestoneCompleted -= ShowCompletion;
        }
    }
}
