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
        private TMP_Text taskTitle;
        private TMP_Text taskDetail;
        private TMP_Text progressText;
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
            Refresh();
        }

        private void Start() { SetOpen(startOpen); }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .25f;
                objectives.Refresh();
                Refresh();
            }
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                if (isOpen) { SetOpen(false); }
                else if (CanOpen()) { SetOpen(true); }
            }
            if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { SetOpen(false); }
            bool gameplayVisible = !isOpen && !movement.IsBlocked && (terminal == null || !terminal.IsOpen) && (machinePanel == null || !machinePanel.IsOpen) && (placement == null || !placement.IsPlacing);
            hudRoot.SetActive(gameplayVisible);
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
            return (terminal == null || !terminal.IsOpen) && (machinePanel == null || !machinePanel.IsOpen) && (placement == null || !placement.IsPlacing) && !movement.IsBlocked;
        }

        private void BuildInterface()
        {
            hudRoot = new GameObject("Current Task HUD", typeof(RectTransform));
            RectTransform hud = (RectTransform)hudRoot.transform;
            hud.SetParent(canvasRoot, false);
            hud.anchorMin = new Vector2(1f, 1f); hud.anchorMax = new Vector2(1f, 1f); hud.pivot = new Vector2(.5f, .5f);
            hud.anchoredPosition = new Vector2(-219f, -220f); hud.sizeDelta = new Vector2(390f, 132f);
            Image hudImage = hudRoot.AddComponent<Image>(); hudImage.color = new Color(.025f, .06f, .09f, .88f);
            PrototypePanelLayout.Text(hud, "CURRENT TASK  •  F1 TEST MENU", new Vector2(0f, 45f), new Vector2(354f, 28f), 16f).alignment = TextAlignmentOptions.Center;
            taskTitle = PrototypePanelLayout.Text(hud, "", new Vector2(0f, 15f), new Vector2(354f, 28f), 19f);
            taskDetail = PrototypePanelLayout.Text(hud, "", new Vector2(0f, -18f), new Vector2(354f, 34f), 14f);
            progressText = PrototypePanelLayout.Text(hud, "", new Vector2(0f, -52f), new Vector2(354f, 22f), 15f);

            RectTransform panel = PrototypePanelLayout.Panel(canvasRoot, "TEST MENU", new Vector2(620f, 500f));
            panel.anchorMin = new Vector2(.5f, .5f); panel.anchorMax = new Vector2(.5f, .5f); panel.anchoredPosition = Vector2.zero;
            menuRoot = panel.gameObject;
            PrototypePanelLayout.Text(panel, "TEST MENU", new Vector2(0f, 205f), new Vector2(540f, 46f), 30f).alignment = TextAlignmentOptions.Center;
            PrototypePanelLayout.Text(panel, "Buttons below simulate progress for testing.", new Vector2(0f, 165f), new Vector2(540f, 28f), 16f).alignment = TextAlignmentOptions.Center;
            menuTaskText = PrototypePanelLayout.Text(panel, "", new Vector2(0f, 126f), new Vector2(540f, 36f), 18f);
            menuWalletText = PrototypePanelLayout.Text(panel, "", new Vector2(0f, 96f), new Vector2(540f, 24f), 15f);
            PrototypePanelLayout.Button(panel, "+$1,000 test money", new Vector2(0f, 20f), new Vector2(400f, 48f), AddTestMoney);
            completeTaskButton = PrototypePanelLayout.Button(panel, "Complete current task (TEST)", new Vector2(0f, -40f), new Vector2(400f, 48f), CompleteCurrentTaskForTest);
            PrototypePanelLayout.Button(panel, "Open terminal", new Vector2(0f, -100f), new Vector2(400f, 48f), OpenTerminal);
            PrototypePanelLayout.Button(panel, "Close / Resume", new Vector2(0f, -160f), new Vector2(400f, 48f), () => SetOpen(false));
            PrototypePanelLayout.Text(panel, "F1 to reopen  /  Escape to resume", new Vector2(0f, -215f), new Vector2(540f, 28f), 16f).alignment = TextAlignmentOptions.Center;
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
            progressText.text = objectives.IsComplete ? "All tasks complete" : $"Progress  {objectives.Progress:0} / {objectives.Target:0}";
            menuTaskText.text = objectives.IsComplete ? "All tasks complete" : "Current: " + objectives.Title;
            menuWalletText.text = economy == null || economy.Wallet == null ? "Wallet unavailable" : "Balance: " + Money.Format(economy.Wallet.Balance);
            if (completeTaskButton != null) { completeTaskButton.interactable = !objectives.IsComplete; }
        }

        private void OnDestroy()
        {
            if (objectives != null) { objectives.OnObjectiveChanged -= Refresh; }
        }
    }
}
