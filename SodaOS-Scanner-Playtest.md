# SodaOS scanner and objectives

The scanner shop uses the existing handheld scanner prefab and its price. The preview was rendered from that prefab. The build uses the current ledger, equipment unlocks and milestone definitions. The HTML was used as an interface reference.

## Changed files

| Area | Files under Assets/PopAndProfit/Scripts |
| --- | --- |
| Shop, navigation and code screen | UI/TerminalAutomationPanel.cs, UI/TerminalHome.cs, UI/TerminalScreen.cs, UI/TerminalSuppliers.cs |
| Progress page and objective HUD | UI/TerminalProgress.cs, UI/TestTaskMenu.cs, Progression/ObjectiveTracker.cs |
| Scanner HUD, feedback and read-only code status | UI/InventoryHud.cs, Interaction/HandheldCodeScanner.cs, Interaction/PlayerInteraction.cs, Player/PlayerTools.cs, Economy/HandheldScannerShop.cs, Economy/CodeLedger.cs |
| Shared panels and bars | UI/PrototypePanelLayout.cs, UI/SodaHudGraphic.cs |

The product preview is Assets/PopAndProfit/Resources/SodaOS/ScannerPreview.png. Unity screenshots are in Screenshots/SodaOS-Scanner.

## Repeatable check

Run AgentScripts/V3/SodaScanner.cs in a fresh warehouse Play Mode session with Unity script eval. It uses disposable test funds, synthetic pointer and Tab events, an aim camera for the physical cap, and direct statistics events to reach the first milestone quickly. Stop Play Mode afterward to discard the test state.

## Unity verification

- At 1920 × 1080, checked insufficient funds and successful purchase with one charge and one scanner. Reopened Tools to verify ownership. Checked invalid and valid scans, paste, submission, duplicate rejection, the used-code batch case, and manual recycling.
- Checked Tab and Shift+Tab, milestone threshold, a single reward, completed and active filters, scrolling, and cursor lock on return.
- Captured the HUD, Codes and Progress at 2560 × 1080 and restored the previous Game view size.
- PP26Factory passed the manual scanner and automated line run with two accepted codes and two refunds. TestFloor reset cleared milestone progress and reward state.
- Physical mouse and keyboard play was not part of the automated checks.
