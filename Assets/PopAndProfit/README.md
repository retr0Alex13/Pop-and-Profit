# Pop & Profit prototype

Open `Assets/Scenes/PopAndProfitPrototype.unity` and press Play. The scene is fully wired as the Lucky Pop retro warehouse, with branded low-poly bottles and tin cans. Bottles release a cap; cans release only the small pull tab and keep their lid attached.

Controls: WASD move, mouse look, E interact, click LMB opens a can instantly; hold LMB throughout bottle opening (release or UI cancels and resets), G drops the active container, Tab cycles carried containers, Esc closes the terminal. Pick up the handheld scanner from the stock counter with E; Q equips/stows it, and LMB copies the code from an opened, visible cap within range. At the terminal, click Paste scanned code and then Submit. Inspecting or opening a cap alone does not fill scanner memory.

Loop: collect sealed stock, open it, read its cap/lid code in the HUD (or look at the loose cap and press E), use the TERMINAL, type the code and submit, then hold the empty container at RECYCLE and press E. Buy bottle or tin can replacements using the separate terminal buttons. All purchases use the same six physical stock slots; take a starting bottle to free a slot before buying.

Rules live in `Settings/GameRules.asset`. Starting balance is $20.00 and the six initial bottles are free. Bottles cost $1.00 and recycle for $1.00; tin cans cost $1.50 and recycle for $2.00. Bottle recycling is clamped to at least the bottle replacement price so a losing streak does not permanently stop play. Can prices/refunds are configured in integer cents; existing bottle/start/upgrade/prize settings remain whole dollars. Wallet arithmetic uses decimal dollars, and all money displays use two decimals. Mixed inventory retains each container's identity and refund.

Total earned includes prizes and recycling, but excludes starting money. Biggest reward tracks code prizes. Counters, balances and upgrades last for the current Play session only.

Carry, movement and opening each have three upgrade levels by default. Prices, increments, base values, prizes and hidden chances are configurable. Every container receives its unique code and fixed outcome when spawned. Unopened, unknown and already submitted codes do not pay. Losing codes pay $0.00 and are still consumed. No probabilities are shown in the game UI.

Tin cans open immediately on left click: only the pull tab falls off, while the full top remains attached. The detached tab carries the inspectable code. The can plays `Assets/Audio/OpenSodaCanSFX.ogg` once on successful opening. Bottle caps visibly twist and lift while held, return to rest on cancel, and detach/fall on completion. Bottles retain timed opening; denied/repeated opening and UI clicks do not trigger the can sound. The existing stereo clip and its import settings are unchanged.

Implementation: CharacterController and Input System; raycast interaction; shared Bottle component with ContainerType identity, BottleCap, PlayerInventory; plain CodeLedger, Wallet and GameStatistics logic; finite BottleStock slots; GameEconomy and PlayerUpgrades; Canvas/TMP screens; event-driven can opening AudioSource. No saving or backend. The 01 / OPEN station accepts one held sealed container with E and opens it over time. It waits at its output until a physical conveyor route connects to 02 / SCAN. The scanner submits the delivered code through the shared ledger once, then holds the empty container for E collection. A full scanner tray backs up the belts; collect and recycle empties manually. Machine opening/transfer durations and conveyor speed are Inspector fields. The older distant machine/conveyor displays remain decorative.

Owned runtime scripts are grouped by responsibility under Scripts/{Containers,Player,Economy,Interaction,UI,Automation,Config}. Art assets are grouped under Art/{Textures,Materials,Meshes,Shaders}; imported source models remain under Art/Fetched. Scene roots are Environment, GameplayStations, Automation, Player, Systems and UI. References and GUIDs are preserved. Runtime probes and authoring scripts live outside Assets under AgentScripts/Automation and AgentScripts/Legacy; historical builders are one-shot tools and must not be rerun on the current scene.

See [art sources](Art/Sources.md) for asset credits. Lighting is fully realtime and requires no bake.



Conveyor construction: B enters/exits build mode; R rotates; C cycles straight/right-corner/left-corner pieces; LMB places; RMB removes an empty piece; Esc exits. Follow the flow arrows from the opener output to the scanner input. Green/red previews show valid/blocked placement. Belts snap to the warehouse floor grid, require matching directional endpoints, and stop containers at gaps or full receivers. Occupied belts cannot be removed. Construction is free and lasts for the current Play session; no belts are preplaced in the saved scene.

