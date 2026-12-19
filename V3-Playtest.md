# Pop & Profit V3 playtest

Unity 6000.7.0f1 on Windows. Open Assets/Scenes/PopAndProfitPrototype.unity, the first enabled build scene. TestFloor retains the V2 GameRules asset. The warehouse uses Assets/PopAndProfit/Settings/GameRulesV3.asset. No package upgrades or save files are needed. A new Play session starts over.

## Український інтерфейс SodaOS

Запускайте Builds/SodaOS-UA/PopAndProfit.exe. Знімки в Screenshots/SodaOS-UA показують інтерфейс Unity з активними ігровими даними.

- Клавіша B відкриває будівельний інвентар у спільному вікні SodaOS. «Розмістити» запускає розміщення на складі.
- «Пляшки» показують фактичні запаси, ціни та маржу. У тестовому цеху доступні два типи тари.
- «Коди» приймають вісім символів з ігрової кришки. Рядок під полем показує пам’ять сканера й останню кришку.
- Перевірка AgentScripts/V3/SodaOS.cs запускається у свіжому сеансі Play Mode складу. Вона використовує тестові кошти й синтетичні клацання.

## SodaOS interface revision

Use Builds/SodaOS/PopAndProfit.exe. Earlier build paths below refer to previous versions. Screenshots/SodaOS contains Unity Play Mode captures at 1920 × 1080. The warehouse starts with $10 and 12 plastic bottles. Higher balances in some previews come from disposable test funds.

### Manual playtest

- [ ] Start empty-handed. Check that only Build appears in the dock. Aim at a counter or terminal for a contextual prompt. Look away to dismiss it.
- [ ] Compare the three Stock rows with Bottles. Buy one plastic bottle, then a crate when affordable. Check both counts and the amount charged. Pick up a bottle at the counter and check the count drops by one.
- [ ] Open a locked bottle card. Confirm the supplier requirements, including the contract fee. Check the wallet after signing.
- [ ] Buy the scanner in Tools. Check that Q now appears and switches between Scanner and Stow. Scan an opened cap, open Codes and paste. Check Enter, a duplicate submission, and the six most recent accepted codes.
- [ ] Scroll Automation through the processing modules. Buy a level and compare a placed machine with a newly built one. Check Player separately.
- [ ] Buy a conveyor in Equipment and open B. Start placement and cancel. Check the pending count, then place it. Open machine settings with F and try Disable, Enable and Move.
- [ ] Check legibility at your usual resolution, prompt timing, and whether Esc returns mouse control without accidentally opening a bottle.

### Repeatable checks

Run AgentScripts/V3/SodaOS.cs via Unity script eval in a fresh warehouse Play Mode session. It uses synthetic pointer events against raycast targets, direct gameplay calls and test funds. It verifies single and crate stock changes, belt purchase, scrolling, automation and player upgrades, scanner ownership, redemption, duplicate rejection and placement entry. Stop Play Mode to discard the fixture. TestFloor uses its own scenario menu and a two-product shop.

## PP-26 · SodaOS HUD and click to open

Use Builds/PP26/PopAndProfit.exe for this revision. The previous milestones below describe earlier builds. Both the warehouse and TestFloor use the existing canvas bindings. The HUD restyles them at runtime, with stock from actual loose units and crates. The amber ring reads PlayerInventory.OpeningProgress. No HTML, example balances or mock items are used in the game.

Take a sealed item with E, then click LMB once. Release immediately and keep moving. P pauses and resumes. With Multi-Opening, one press starts the eligible group. Each item reveals its own code when ready. The ring and input lock last until the slowest item finishes. Tab after completion cycles the items. Redeem each code at the terminal and recycle the empty independently.

Open Upgrades → Player Upgrades → Opening speed. Edit GameRulesV3.asset for the warehouse or GameRules.asset for TestFloor under Assets/PopAndProfit/Settings. Base durations, openingFactors and openingPrices control the shop and the manual cycle. Machine upgrades use their own definitions.

| Level | Price | Plastic | Can | Glass |
| --- | ---: | ---: | ---: | ---: |
| 0 | Free | 2.0 s | 0.5 s | 1.0 s |
| 1 | $10 | 1.6 s | 0.4 s | 0.8 s |
| 2 | $25 | 1.2 s | 0.3 s | 0.6 s |
| 3 | $75 | 0.8 s | 0.2 s | 0.4 s |
| 4 | $150 | 0.4 s | 0.1 s | 0.2 s |

### Verification

Run each helper with unity command script eval --file AgentScripts/V3/NAME.cs in a disposable warehouse Play Mode session. The helpers use virtual input and direct calls. PP26Input can also run immediately after PP26Timing. Screenshots and the timing log are under Screenshots/PP26.

- PP26Timing checked 15 durations within one frame and a 0.1596 s frame for the shortest can. Tested $0.01 short, exact funds, repeated button invocation, maximum level and $260 cumulative cost. Each code and refund was accepted once.
- PP26Input checked tap, long hold, no queue, scanner priority, UI dismissal, P pause with frozen progress, blocked actions, ownership loss, disable and a mixed three-item batch.
- PP26Factory ran the manual starter item beside an opener, scanner and recycler. A fixture camera targeted the physical cap. Scanner copy, terminal paste, duplicate rejection, payouts and independent speed tracks passed. TestFloor separately opened glass in one second.
- Visual review caught a missing CanvasRenderer and an action label hidden by its background. Both were fixed and rechecked. Still check physical input, sound balance, very short cycles and HUD readability on your monitor.

### Changed files under Assets/PopAndProfit/Scripts

- UI — InventoryHud, EconomyHud, InteractionHud, SodaHudGraphic, TerminalArt, TestTaskMenu, UpgradePanel, TerminalScreen, BuildMenu, MachineManagementPanel.
- Player — PlayerInventory, PlayerTools, PlayerMovement, PlayerUpgrades. Interaction — PlayerInteraction. Containers — ContainerOpeningVisuals.
- Config — GameRules. Progression — ObjectiveTracker. Economy — BottleStock, SupplyCrate, GameEconomy. Automation — BottleHopper, EquipmentPlacement.

## V3.G global upgrade playtest

Use Builds/V3-Global/PopAndProfit.exe. The earlier V3 build and its results below are the baseline. Start a fresh game and open Upgrades → Automation Upgrades. GameRulesV3 → Factory Upgrades contains all values and prices. Levels exist for the current run. The versioned FactoryProgress snapshot is for future integration only.

- GU-01 and GU-02. One terminal click charged $300 for three openers. A second immediate click was ignored. A fourth opener inherited 2 seconds. The same item stayed halfway through its cycle. The maximum level rejected another purchase.
- GU-03. Contracts alone left automation locked. The $250 aluminum and $750 glass modules applied to existing and subsequently placed openers. A blocked Hopper resumed after aluminum processing was unlocked.
- GU-04. A paused machine stayed paused through relocation and regained the correct speed when enabled. One can moved through a straight belt and both turns during upgrades without a position jump. The scanner retained normalized progress, the recycler retained its queue and the item produced one submission and one refund.
- GU-05. A new session reset the tracks and modules. Tested underfunded purchases, stale requests, simultaneous supplier settings and repeated initialization. Each supplier retains its own product and purchasing switch. Configurable experimental supplier tracks use batches 6/12/18/24, intervals 10/8/6/4 seconds and buffers 24/48/96/192.
- Run AgentScripts/V3/global.cs and AgentScripts/V3/globalLine.cs separately with unity command script eval --file in fresh warehouse Play Mode sessions. They use fixture funds, simulated eligibility and direct API calls. The second writes Temp/GlobalLine.txt. Check interaction feel, device audio and the new prices in normal Windows play.

## Controls and settings

- E takes a unit, operates the terminal or loads a machine. Click LMB once for any sealed container. Tab cycles items. G drops the current item.
- Terminal Home → Suppliers lists contracts, singles and full crates. The starter crate contains 12 plastic bottles. Plastic costs $1 and refunds $1. Aluminum unlocks after 50 openings for $50, costs $1.50 and refunds $2. Glass unlocks after 500 for $300, costs $5 and refunds $7. The glass hand opener is implicit in the contract. No held input is needed.
- F carries a crate. E transfers what fits into a Hopper. G sets it on a clear flat surface. Full crates hold 24 plastic bottles or cans, or 12 glass bottles.
- Tools sells the handheld scanner. Q equips it, LMB copies a revealed code. Paste on Bottles. Buy scanner memory and batch submission on Upgrades, then redeem the latest five unique scans on Tools. Upgrades also offers multi-opening, limited by carry capacity.
- Buy equipment on Machines. B opens owned stock, R rotates, LMB places, Escape cancels. F manages placed machines. Use F to disable or resume one machine. Buy processing modules once for all openers in Automation Upgrades. Recover incompatible stock through the Hopper or belt panel.
- At 500 machine openings, buy an Auto Supplier for $1,500. Connect its output to a Hopper, select a contract and explicitly enable spending. Changing product stops purchasing. The $100 reserve is shared. It does not block manual purchases. Check the supplier panel for the pause reason.
- Configure prices, thresholds, durations and crate sizes on GameRulesV3. Equipment assets and prefabs are in Assets/PopAndProfit/AutomationV2. Supplier defaults are 24 slots, orders of six every ten seconds at or below 25%. Manual upgrade prices live in PlayerUpgrades and HandheldCodeScanner. F1 test controls are limited to debug builds/editor. No grants occur on launch.

## Original V3 evidence

The automated checks use disposable Play Mode sessions, virtual input or direct game calls. Accelerated results cannot establish normal progression time. The V2 baseline used the V2 preset after repairing the Unity 6000.7 audio API incompatibility.

| Scope | Evidence and outstanding checks |
| --- | --- |
| PP-01–05 | V2 warehouse showed $20 and two slots. One retained outcome, duplicate rejection, separate recycling and three parallel direct lines exercised. Existing BuildMenuChecks, CapInteractionChecks and TurnChecks passed in Play Mode with simulated input. The shared-counter cap test initially conflicted with concurrent production and passed in isolation. |
| PP-06 | V2 rules on a disposable warehouse copy at 25×, no grants. $20 to start, $4 after handheld at 1.14 s, $979 after opener at 11.41 s, $771 after full line at 33.64 s, $569 after two individual loads, a concurrent manual redemption and Hopper upgrade at 33.81 s. Natural pacing pending. |
| PP-07 | V3 repeat with accelerated machine timings processed 334 plastic, 333 aluminum and 333 glass. Moved a busy scanner during transfer and restored it. 1,000 submitted and 1,000 recycled. Wallet change $6,136 equals $3,331 refunds, $1,345 rewards and $1,460 milestone credits. Free fixture stock, no purchase costs in that interval. |
| PP-08 | StandaloneWindows64 → Builds/V3/PopAndProfit.exe. The sole packaged level contains warehouse, terminal and stock objects. Cold launch initialized D3D12, PhysX and input. Direct3D reported a failed info-queue query (0x80004002). No URP exceptions appeared. Full standalone gameplay, audio and physical controls still need verification. |
| PP-09–11 | Play Mode confirmed $10, one slot, 12 starter units, first payout $3 and duplicate rejection. Unity checks passed for 49/50 and 499/500 with one-cent shortfalls, exact fees and repeats. Isolated C# tests covered the advance and jackpot preservation. Glass uses the existing bottle with green finish and metallic crown, and reuses opening audio. |
| PP-12–13 | Partial load 12 into 5 free slots left 7 twice. Physical placement and obstructed delivery require human review. |
| PP-14–16 | Machine glass module and mixed production exercised. A three-item batch without holding LMB opened aluminum and glass while leaving plastic sealed. Six unique scanner targets scanned twice retained five entries. One code was redeemed before submission. Four accepted, one rejected, memory cleared. |
| PP-17–18 | Auto Supplier gate false at 499 and true at 500 machine openings. The $1,499.99 purchase failed, $1,500 succeeded. At $109, only one supplier ordered six cans, leaving $100. Two separate direct lines ran at 1× for 600 wall seconds with default durations. Aluminum and glass combined produced 208 submissions and 207 refunds. Wallet $23,257 to $23,658 after the initial orders. A manual submission and refund succeeded while both suppliers remained enabled. |
| PP-19–21 | Rendered Suppliers, Machines and Upgrades inspected. The initial stress test exposed accumulating scanner caps. Loose scanned caps now expire after eight seconds. In the ten-minute run, minute 2–10 samples showed 59–65 active caps, 49–55 active audio sources and approximately 2.94–3.01 GB total editor allocation. These are samples, not a player memory profile. |

## Accelerated campaign

The V3 run used only starter plastic and paid plastic purchases. It started at $10. The handheld cost $25 at 1.21 seconds ($2 left), the opener cost $250 at 9.34 seconds ($900 left), and scanner, recycler and Hopper completed the line at 31.86 seconds ($682 left). The supplier was purchased at 168.20 seconds after 717 machine openings and 47 Hopper loads ($110 left). Another 51 refunds completed by 180.45 seconds without a refill ($131 left). This used a virtual mouse, direct shop and placement calls, a synthetic floor and 25× time. Hitting 100 openings within a real minute awarded $1,000 very early. Do not use these times as estimates for human players.

## Repeatable checks

The implementation is under Assets/PopAndProfit/Scripts in Automation, Config, Containers, Economy, Interaction, Player, Progression and UI. The warehouse references GameRulesV3 and the AutoSupplier definition and prefab. ProjectSettings/EditorBuildSettings.asset points to the warehouse. No other scenes are required to launch.

Use a separate fresh warehouse Play Mode session per fixture. Local helpers under AgentScripts/V3 follow this workspace's ignored AgentScripts convention. Run from the project folder with Unity CLI and the Pipeline package. Stop Play Mode after each check.

- `unity command script eval --file AgentScripts/V3/quick.cs` checks the initial state, partial load and one-shot payouts.
- `unity command script eval --file AgentScripts/V3/gate.cs` uses simulated openings and disposable balances. It checks the contract boundaries, one cent short, exact payments, duplicate contracts, supplier gate and reserve contention.
- `unity command script eval --file AgentScripts/V3/progress.cs` uses a synthetic floor, simulated mouse, direct game calls and accelerated time. Read Temp/Campaign-V3.txt. This is a purchase and placement smoke test. The production-rate milestone can pay far earlier than in normal play.

## Remaining human playtest

1. Use a clean warehouse at normal speed with no F1. Time the first handheld, opener, connected line and automatic order from spawn. Record balance after each purchase. For a V2 comparison, use the original GameRules on stock, economy and player upgrades in a disposable warehouse copy. Start at $20 and two slots. Buy one full line, hand-feed and upgrade it. Submit a manual code while it runs.
2. Try blocked delivery by filling every marked slot. Confirm no debit, then clear a slot and retry. Carry and place on a flat surface. Load incompatible stock into a disconnected Hopper, reconnect to a plastic-only opener, recover it and install both modules. Move the opener and confirm both persist.
3. Check cap readability, glass click timing, plastic tap and interruption, sound levels and scanner aim on real devices. Move an occupied belt, disconnect during travel, restore each turn and look for a single payout. Check a loose cap separately.
4. Compare matched ten-minute runs with one product per line, identical equipment levels, full initial buffers and the same reserve. Log codes, refunds, supply spend, start/end stock and refill trips per product. Separate machine and contract spend from operating cash flow. Compare with modules disabled on fresh openers before changing prices.

- `unity command script eval --file AgentScripts/V3/compare.cs` runs three isolated supplier lines sequentially in a fresh warehouse. Each has a straight belt feeding a Hopper, opener, scanner and recycler. This uses injected funds and contract eligibility, unlike the progression test. Output goes to Temp/Comparison.txt.

## Short production samples

The following are three simulated minutes per product at 15×, starting empty. Each line used the default machine settings, automatically replenished through a belt and needed zero manual refill trips. Units in stock include every buffer and in-flight item. Spend is inferred from refunds plus remaining items at the unit purchase price. All submitted codes in these samples had reached recycling by the cutoff.

| Product | Codes/min | Code prizes | Refunds | Purchases | Net cash | Remaining units |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Plastic | 9.33 | $21 | $28 | $60 | −$11 | 32 |
| Aluminum | 11.00 | $77 | $66 | $99 | +$44 | 33 |
| Glass | 9.33 | $39 | $196 | $300 | −$65 | 32 |

Glass ended with $160 of inventory at cost. The short windows include initial stock purchases and random prize variation. They are unsuitable for ranking steady-state profitability.

## Balance interpretation

In V3.G the aluminum contract and global processing module cost $300 combined, equivalent to 600 units at the guaranteed $0.50 margin. Glass costs $1,050 combined, equivalent to 525 units at $2 margin. This excludes prize revenue and throughput gains. It does not establish how long the gates delay actual players. Keep the current settings until matched runs are available.



## V4 continuation

See [Prototype V4](Docs/PrototypeV4.md) for the campaign, persistence, Windows build and acceptance evidence after V3. The historical V3 results above are unchanged.
