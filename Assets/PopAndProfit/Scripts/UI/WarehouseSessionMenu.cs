using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PopAndProfit
{
    [Serializable]
    internal sealed class WarehouseEndingResults
    {
        public string winningCode;
        public double activeSeconds;
        public int opened;
        public int checkedCodes;
        public int recentOpenings;
        public int recentChecked;
        public int peakOpenings;
        public int milestonesCompleted;
        public int milestoneCount;
        public int machineCount;
    }

    [DefaultExecutionOrder(-300)]
    internal sealed class WarehouseSessionMenu : MonoBehaviour
    {
        private const string WAREHOUSE_SCENE = "PopAndProfitPrototype";
        private enum Page { Starting, Title, Overwrite, Intro, Playing, Pause, Settings, Credits, Ending, Loading }

        internal static bool IsInstalled { get; private set; }

        private Page page = Page.Starting;
        private Page settingsReturnPage;
        private PlayerMovement movement;
        private EquipmentPlacement placement;
        private ConveyorBuilder conveyorBuilder;
        private TerminalScreen terminal;
        private MachineManagementPanel machinePanel;
        private GameEconomy economy;
        private MilestoneManager milestones;
        private WarehouseMenuView view;
        private WarehouseMenuSettings settings;
        private bool ownsPause;
        private float priorTimeScale;
        private bool priorAudioPause;
        private bool pendingEnding;
        private bool quitApproved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallOnSceneLoad()
        {
            IsInstalled = false;
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        private static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == WAREHOUSE_SCENE && !IsInstalled)
            {
                new GameObject("Warehouse Session Menu").AddComponent<WarehouseSessionMenu>();
            }
        }

        private void Awake()
        {
            IsInstalled = true;
            movement = FindAnyObjectByType<PlayerMovement>();
            placement = FindAnyObjectByType<EquipmentPlacement>();
            conveyorBuilder = FindAnyObjectByType<ConveyorBuilder>();
            terminal = FindAnyObjectByType<TerminalScreen>();
            machinePanel = FindAnyObjectByType<MachineManagementPanel>();
            economy = FindAnyObjectByType<GameEconomy>();
            milestones = FindAnyObjectByType<MilestoneManager>();
            settings = new WarehouseMenuSettings(movement);
            view = new WarehouseMenuView(transform);
            economy.OnJackpotRedeemed += CaptureEnding;
            Application.wantsToQuit += SaveBeforeClose;
            Freeze();
            view.Begin("Pop & Profit");
        }

        private void OnDestroy()
        {
            Application.wantsToQuit -= SaveBeforeClose;
            if (economy != null)
            {
                economy.OnJackpotRedeemed -= CaptureEnding;
            }
            Unfreeze(false);
            IsInstalled = false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            bool escape = keyboard.escapeKey.wasPressedThisFrame;
            if (!escape && !keyboard.pKey.wasPressedThisFrame)
            {
                return;
            }

            switch (page)
            {
                case Page.Playing:
                    if (!movement.IsBlocked && !placement.IsPlacing && !conveyorBuilder.IsBuilding)
                    {
                        ShowPause();
                    }
                    break;
                case Page.Pause:
                    Resume();
                    break;
                case Page.Settings when escape:
                    BackFromSettings();
                    break;
                case Page.Credits when escape:
                case Page.Overwrite when escape:
                    ShowTitle();
                    break;
            }
        }

        private void LateUpdate()
        {
            if (page == Page.Starting)
            {
                if (!SessionSave.HasActiveGame)
                {
                    ShowTitle();
                }
                else if (SessionSave.ShowIntro)
                {
                    ShowIntro();
                }
                else
                {
                    Resume();
                }
            }

            if (pendingEnding)
            {
                pendingEnding = false;
                CloseGameplayMenus();
                bool saved = SessionSave.SaveNow();
                ShowEnding();
                if (!saved)
                {
                    ShowSaveError();
                }
            }
            else if (page == Page.Pause || page == Page.Ending)
            {
                view.ObserveSaveError(SessionSave.LastError);
            }
            view.SelectInitialControl();
        }

        private void ShowTitle()
        {
            page = Page.Title;
            view.Begin("Pop & Profit", "Кампанія Lucky Pop");
            bool canContinue = SessionSave.HasSave;
            view.MenuButton("Продовжити", ContinueGame, canContinue ? SodaHudGraphic.Mint : (Color?)null).interactable = canContinue;
            view.MenuButton("Нова гра", BeginNewGame);
            view.MenuButton("Налаштування", () => ShowSettings(Page.Title));
            view.MenuButton("Автори", ShowCredits);
            view.MenuButton("Вийти", Quit);
            if (string.IsNullOrEmpty(SessionSave.LastError))
            {
                view.SetStatus(SessionSave.ContinueNotice, SodaHudGraphic.Muted);
            }
            else
            {
                ShowSaveError();
            }
        }

        private void BeginNewGame()
        {
            if (!SessionSave.HasSaveData)
            {
                StartNewGame();
                return;
            }

            page = Page.Overwrite;
            view.Begin("Почати нову гру?");
            view.Paragraph("Під час першого збереження нова гра замінить поточне збереження.");
            view.MenuButton("Назад", ShowTitle);
            view.MenuButton("Почати нову гру", StartNewGame, SodaHudGraphic.Amber);
        }

        private void StartNewGame()
        {
            ShowLoading();
            SessionSave.StartNewGame();
        }

        private void ContinueGame()
        {
            ShowLoading();
            if (!SessionSave.ContinueGame())
            {
                ShowTitle();
                ShowSaveError();
            }
        }

        private void ShowLoading()
        {
            page = Page.Loading;
            view.Begin("Завантаження складу");
        }

        private void ShowIntro()
        {
            page = Page.Intro;
            view.Begin("Ваша перша зміна", "Кампанія Lucky Pop");
            view.Paragraph("Lucky Pop сховала серед своїх напоїв один промокод на " +
                Money.Format(CodeLedger.GrandPrize) + ". На цьому складі ви почнете з невеликої партії напоїв. " +
                "Відкривайте тару, перевіряйте коди в SodaOS і здавайте порожню тару на переробку. " +
                "За виручені кошти можна купити нові партії та зібрати автоматичну лінію.");
            view.MenuButton("Почати зміну", FinishIntro, SodaHudGraphic.Mint);
        }

        private void FinishIntro()
        {
            SessionSave.ShowIntro = false;
            Resume();
        }

        private void ShowPause()
        {
            page = Page.Pause;
            Freeze();
            view.Begin("Пауза", "Pop & Profit");
            view.MenuButton("Продовжити гру", Resume, SodaHudGraphic.Mint);
            view.MenuButton("Зберегти", Save);
            view.MenuButton("Налаштування", () => ShowSettings(Page.Pause));
            view.MenuButton("Головне меню", ReturnToTitle);
            view.MenuButton("Вийти", Quit);
            if (SessionSave.EndingResults != null)
            {
                view.MenuButton("Підсумки кампанії", ShowEnding);
            }
        }

        private void Resume()
        {
            page = Page.Playing;
            view.Hide();
            Unfreeze(true);
        }

        private void ShowSettings(Page returnPage)
        {
            settingsReturnPage = returnPage;
            page = Page.Settings;
            view.Begin("Налаштування");
            view.Setting("Гучність", settings.VolumeLabel, settings.RaiseVolume, settings.LowerVolume);
            view.Setting("Чутливість миші", settings.SensitivityLabel, settings.RaiseSensitivity, settings.LowerSensitivity);
            view.Setting("Режим екрана", settings.DisplayLabel, settings.ToggleDisplay);
            view.MenuButton("Назад", BackFromSettings, SodaHudGraphic.Mint);
        }

        private void BackFromSettings()
        {
            if (settingsReturnPage == Page.Title)
            {
                ShowTitle();
            }
            else
            {
                ShowPause();
            }
        }

        private void ShowCredits()
        {
            page = Page.Credits;
            view.Begin("Автори", "Pop & Profit");
            view.Paragraph("Гра та інтерфейс SodaOS — команда Pop & Profit.\n\n" +
                "Ігровий рушій — Unity. Сторонні матеріали — Kenney / Everything Library, " +
                "Panoramic Cartoon Skybox, Cosmic Retro Computer та EKstudio Factory Demo.");
            view.MenuButton("Назад", ShowTitle, SodaHudGraphic.Mint);
        }

        private void CaptureEnding(string winningCode)
        {
            var statistics = economy.Statistics;
            var ledger = economy.Stock.Ledger;
            var ending = new WarehouseEndingResults
            {
                winningCode = winningCode,
                activeSeconds = SessionSave.ActivePlaySeconds,
                opened = ledger.PromotionalOpenings,
                checkedCodes = ledger.UniqueCodesChecked,
                recentOpenings = statistics.BottlesOpenedPerMinute,
                recentChecked = statistics.CodesScannedPerMinute,
                peakOpenings = statistics.PeakOpeningsPerMinute,
                machineCount = FindObjectsByType<EquipmentInstance>(FindObjectsInactive.Include).Length
            };

            if (milestones != null)
            {
                foreach (MilestoneDefinition milestone in milestones.Milestones)
                {
                    if (milestone == null)
                    {
                        continue;
                    }
                    ending.milestoneCount++;
                    if (milestone.IsCompleted)
                    {
                        ending.milestonesCompleted++;
                    }
                }
            }

            SessionSave.EndingResults = ending;
            pendingEnding = true;
        }

        private void ShowEnding()
        {
            page = Page.Ending;
            Freeze();
            WarehouseEndingResults ending = SessionSave.EndingResults;
            view.Begin("Ви зірвали джекпот!", "Підсумки Lucky Pop");
            view.Ending(ending, Money.Format(CodeLedger.GrandPrize));
            view.MenuButton("Продовжити гру", Resume, SodaHudGraphic.Mint);
            view.MenuButton("Головне меню", ReturnToTitle);
        }

        private void CloseGameplayMenus()
        {
            if (terminal != null && terminal.IsOpen)
            {
                terminal.Close();
            }

            if (machinePanel != null && machinePanel.IsOpen)
            {
                machinePanel.Close();
            }
        }

        private void Save()
        {
            if (SessionSave.SaveNow())
            {
                view.SetStatus("Гру збережено.", SodaHudGraphic.Mint);
            }
            else
            {
                ShowSaveError();
            }
        }

        private void ReturnToTitle()
        {
            if (SessionSave.SaveNow())
            {
                ShowLoading();
                SessionSave.ReturnToTitle();
            }
            else
            {
                ShowSaveError();
            }
        }

        private void ShowSaveError()
        {
            view.SetStatus(SessionSave.LastError, SodaHudGraphic.Amber);
        }

        private void Quit()
        {
            Application.Quit();
        }

        private bool SaveBeforeClose()
        {
            if (Application.isEditor) return true;
            if (quitApproved || !SessionSave.HasActiveGame)
            {
                return true;
            }

            if (page == Page.Loading)
            {
                return false;
            }

            CloseGameplayMenus();
            Freeze();
            quitApproved = SessionSave.SaveNow();
            if (!quitApproved)
            {
                ShowPause();
                ShowSaveError();
            }
            return quitApproved;
        }

        private void Freeze()
        {
            if (!ownsPause)
            {
                priorTimeScale = Time.timeScale;
                priorAudioPause = AudioListener.pause;
                ownsPause = true;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            movement.SetSessionMenuOpen(true);
        }

        private void Unfreeze(bool resumeGameplay)
        {
            if (!ownsPause)
            {
                return;
            }

            Time.timeScale = priorTimeScale;
            AudioListener.pause = priorAudioPause;
            ownsPause = false;
            if (resumeGameplay)
            {
                movement.SetSessionMenuOpen(false);
            }
        }
    }
}
